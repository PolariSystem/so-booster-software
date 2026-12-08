[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$fixture = & (Join-Path $PSScriptRoot 'New-Fixture.ps1')
& (Join-Path $PSScriptRoot 'Verify-StorageScan.ps1') -FixturePath $fixture

function Assert-Cleanup([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}

$exclusion = Join-Path $fixture 'keep'
$stale = Join-Path $fixture 'review\stale.bin'
$unchanged = Join-Path $fixture 'keep-extra\stale.bin'
$folder = Join-Path $fixture 'empty'
$approve = [Func[bool]]{ $true }
$decline = [Func[bool]]{ $false }
$token = [Threading.CancellationToken]::None
$scan = [DaBeasto.Storage.StorageScan]::new($fixture, 180, [string[]]@($exclusion), $null)

$beforeOpen = $scan.CompleteReview($token)
$previousAccess = [IO.File]::GetLastAccessTimeUtc($stale)
$sharing = [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete
$openFile = [IO.File]::Open($stale, [IO.FileMode]::Open, [IO.FileAccess]::Read, $sharing)
try {
    $standard = $scan.CompleteReview($token)
    Assert-Cleanup ($standard.Candidates.Path -notcontains $stale) 'A standard scan showed a file that another handle had open.'
    $deepScan = [DaBeasto.Storage.StorageScan]::new($fixture, 180, [string[]]@($exclusion), $null, [DaBeasto.Storage.StorageScanMode]::Deep)
    $deep = $deepScan.CompleteReview($token)
    $atRisk = $deep.Candidates | Where-Object Path -eq $stale
    Assert-Cleanup ($atRisk.Status.ToString() -eq 'InUse' -and !$atRisk.CanDelete -and !$atRisk.Preselected) 'A deep scan failed to report the in-use file as ineligible.'
    try {
        $null = $deep.PrepareCleanup([string[]]@($stale))
        throw 'A deep review accepted an in-use file.'
    }
    catch [ArgumentException] {}
    $openedAfterScan = $beforeOpen.PrepareCleanup([string[]]@($stale)).Execute($approve, $null, $token)
    Assert-Cleanup ($openedAfterScan.Skipped -eq 1 -and $openedAfterScan.Deleted -eq 0 -and
        (Test-Path -LiteralPath $stale)) 'An item opened after scan was affected by cleanup.'
}
finally {
    $openFile.Dispose()
    [IO.File]::SetLastAccessTimeUtc($stale, $previousAccess)
}

$review = $scan.CompleteReview($token)
$selection = [string[]]@($review.Candidates | Where-Object Preselected | ForEach-Object Path)

$declined = $review.PrepareCleanup($selection).Execute($decline, $null, $token)
Assert-Cleanup ($declined.State.ToString() -eq 'Declined' -and $declined.NotProcessed -eq 3 -and
    (Test-Path -LiteralPath $stale) -and (Test-Path -LiteralPath $unchanged) -and
    (Test-Path -LiteralPath $folder)) 'Declining the review changed the fixture.'

try {
    $null = $review.PrepareCleanup([string[]]@((Join-Path $exclusion 'nested\excluded.bin')))
    throw 'The review accepted an excluded item.'
}
catch [ArgumentException] {}

$oldFixtureFile = Get-Item -LiteralPath $stale
$created = $oldFixtureFile.CreationTimeUtc
$modified = $oldFixtureFile.LastWriteTimeUtc
$accessed = $oldFixtureFile.LastAccessTimeUtc
$original = Join-Path $exclusion 'original-after-review.bin'
Move-Item -LiteralPath $stale -Destination $original
[IO.File]::WriteAllBytes($stale, [byte[]]::new(8192))
[IO.File]::SetCreationTimeUtc($stale, $created)
[IO.File]::SetLastWriteTimeUtc($stale, $modified)
[IO.File]::SetLastAccessTimeUtc($stale, $accessed)
$newChild = Join-Path $folder 'added-after-review.txt'
[IO.File]::WriteAllText($newChild, 'This file was added after the cleanup preview.')

$outcomes = [System.Collections.Generic.List[DaBeasto.Storage.StorageRemovalResult]]::new()
$observe = [Action[DaBeasto.Storage.StorageRemovalResult]]{ param($result) $outcomes.Add($result) }
$plan = $review.PrepareCleanup($selection)
$confirmations = [Collections.Generic.List[bool]]::new()
$countApproval = [Func[bool]]{ $confirmations.Add($true); $true }
$report = $plan.Execute($countApproval, $observe, $token)
Assert-Cleanup ($confirmations.Count -eq 1) 'A cleanup must ask for one confirmation.'
$skipped = @($outcomes | Where-Object { $_.Outcome.ToString() -eq 'Skipped' })
$preserved = $skipped.Path -contains $stale -and $skipped.Path -contains $folder -and
    (Test-Path -LiteralPath $stale) -and (Test-Path -LiteralPath $newChild) -and
    (Test-Path -LiteralPath $original) -and (Test-Path -LiteralPath (Join-Path $exclusion 'nested\excluded.bin'))
Assert-Cleanup $preserved 'A replacement, newly populated folder, or excluded file was affected.'

$deletedResult = $outcomes | Where-Object Path -eq $unchanged
Assert-Cleanup ($deletedResult.Outcome.ToString() -eq 'Deleted' -and $report.Deleted -eq 1 -and
    !(Test-Path -LiteralPath $unchanged)) 'The unchanged approved file was not permanently deleted.'

$sealedEmpty = Join-Path $fixture 'confirmed-empty'
$null = New-Item -ItemType Directory -Path $sealedEmpty
$pickEmpty = [Func[DaBeasto.Storage.StorageCandidate,bool]]{ param($item) $item.Path -eq $sealedEmpty }
$emptyPlan = $scan.PrepareCleanup($pickEmpty, $token)
$completed = $emptyPlan.Execute($approve, $null, $token)
Assert-Cleanup ($completed.Deleted -eq 1 -and !(Test-Path -LiteralPath $sealedEmpty)) 'The confirmed empty folder was not removed.'

$cancel = [Threading.CancellationTokenSource]::new()
try {
    $unprocessed = $scan.PrepareCleanup($null, $token)
    $cancel.Cancel()
    $cancelled = $unprocessed.Execute($approve, $null, $cancel.Token)
    $nothingProcessed = $cancelled.State.ToString() -eq 'Cancelled' -and $cancelled.NotProcessed -eq $unprocessed.Items.Count
    Assert-Cleanup $nothingProcessed 'Cancelling the cleanup did not preserve its selection.'
}
finally { $cancel.Dispose() }

Write-Output 'PASS. Standard and deep file-use checks, one confirmation, cancellation, exclusions, replacement detection, and exact permanent removal.'
Write-Output "Disposable cleanup fixture: $fixture"
