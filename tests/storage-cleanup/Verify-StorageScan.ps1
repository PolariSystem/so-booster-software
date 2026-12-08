[CmdletBinding()]
param([string]$FixturePath)

$ErrorActionPreference = 'Stop'
if (!$FixturePath) {
    $FixturePath = & (Join-Path $PSScriptRoot 'New-Fixture.ps1')
}

$fixture = Get-Item -LiteralPath $FixturePath -Force
$fixtureHome = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'fixtures')).Path
if (!$fixture.PSIsContainer -or [IO.Path]::GetDirectoryName($fixture.FullName) -ne $fixtureHome -or
    $fixture.Attributes.HasFlag([IO.FileAttributes]::ReparsePoint) -or
    !(Test-Path -LiteralPath (Join-Path $fixture.FullName '.dabeasto-test-fixture') -PathType Leaf)) {
    throw 'Select a generated fixture directly inside tests/storage-cleanup/fixtures.'
}

if (!('DaBeasto.Storage.StorageScan' -as [type])) {
    $repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
    $sourceDirectories = (Join-Path $repo 'src/DaBeasto.Storage'), (Join-Path $repo 'src/DaBeasto.Storage.Tool')
    $sourceFiles = Get-ChildItem -LiteralPath $sourceDirectories -Filter '*.cs' -File | ForEach-Object FullName
    Add-Type -Path $sourceFiles -CompilerOptions '/nullable:enable'
}

function Assert-Result([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}

$scope = $fixture.FullName
$excluded = Join-Path $scope 'keep'
$stale = Join-Path $scope 'review\stale.bin'
$sibling = Join-Path $scope 'keep-extra\stale.bin'
$empty = Join-Path $scope 'empty'
$scan = [DaBeasto.Storage.StorageScan]::new($scope, 180, [string[]]@($excluded.ToUpperInvariant()), $null)
$findings = @($scan.Enumerate([Threading.CancellationToken]::None))
$candidates = @($findings | Where-Object { $_ -is [DaBeasto.Storage.StorageFinding+Candidate] } | ForEach-Object Item)
Assert-Result ($candidates.Count -eq 3 -and $candidates.Path -contains $stale -and
    $candidates.Path -contains $sibling -and $candidates.Path -contains $empty) 'Unexpected candidates.'
$skipEntries = @($findings | Where-Object { $_ -is [DaBeasto.Storage.StorageFinding+Skipped] })
Assert-Result (@($skipEntries | Where-Object { $_.Path -eq $excluded -and $_.Reason -eq 'User exclusion' }).Count -eq 1) 'The excluded subtree must be skipped at its root.'
Assert-Result (@($skipEntries | Where-Object Path -Like ($excluded + '\*')).Count -eq 0) 'The scanner entered the excluded subtree.'

$selected = [DaBeasto.Storage.StorageCandidate[]]@($candidates | Where-Object Preselected)
$totals = [DaBeasto.Storage.StorageSelection]::Summarize($selected)
Assert-Result ($totals.SelectedFiles -eq 2 -and $totals.SelectedEmptyFolders -eq 1 -and
    $totals.LogicalBytes -eq 16384 -and $totals.KnownEstimatedReclaimableBytes -gt 0 -and
    $totals.FilesWithUnknownEstimate -eq 0) "Unexpected automatic selection totals: $totals"
$revised = [DaBeasto.Storage.StorageSelection]::Summarize(
    [DaBeasto.Storage.StorageCandidate[]]@($selected | Where-Object Path -ne $stale))
Assert-Result ($revised.SelectedFiles -eq 1 -and $revised.SelectedEmptyFolders -eq 1 -and
    $revised.LogicalBytes -eq 8192 -and
    $revised.KnownEstimatedReclaimableBytes -lt $totals.KnownEstimatedReclaimableBytes) 'The deselected file still contributes to the totals.'

$cancellation = [Threading.CancellationTokenSource]::new()
try {
    $cancellation.Cancel()
    try {
        $null = @($scan.Enumerate($cancellation.Token))
        throw 'A cancelled scan completed.'
    }
    catch [OperationCanceledException] {}
}
finally {
    $cancellation.Dispose()
}

$originalOutput = [Console]::Out
$capture = [IO.StringWriter]::new()
try {
    [Console]::SetOut($capture)
    $code = [DaBeasto.Storage.Tool.Program]::Main([string[]]@('scan', $scope, '--days', '180', '--exclude', $excluded))
    $records = @($capture.ToString() -split '\r?\n' | Where-Object { $_ } | ConvertFrom-Json)
    $summary = $records[-1]
    Assert-Result ($code -eq 0 -and $summary.type -eq 'summary' -and
        $summary.selection.selectedFiles -eq 2 -and $summary.selection.selectedEmptyFolders -eq 1 -and
        $summary.selection.knownEstimatedReclaimableBytes -eq $totals.KnownEstimatedReclaimableBytes) 'The console summary did not match the library.'
}
finally {
    [Console]::SetOut($originalOutput)
    $capture.Dispose()
}

Write-Output "PASS. Two files and one empty folder selected, 16384 logical bytes, $($totals.KnownEstimatedReclaimableBytes) estimated bytes."
Write-Output "Fixture: $scope"
