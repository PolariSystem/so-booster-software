[CmdletBinding()]
param(
    [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9-]{0,47}$')]
    [string]$Name = ('scan-' + [guid]::NewGuid().ToString('N'))
)

$ErrorActionPreference = 'Stop'
$fixtureHome = Join-Path $PSScriptRoot 'fixtures'
if (!(Test-Path -LiteralPath $fixtureHome)) {
    $null = New-Item -ItemType Directory -Path $fixtureHome
}
$fixturePath = Join-Path $fixtureHome $Name
if (Test-Path -LiteralPath $fixturePath) {
    throw 'This fixture already exists. Use a different name for a fresh fixture.'
}

$folders = @('review', 'empty', 'keep\nested', 'keep-extra', 'recent', 'hidden-child')
foreach ($folder in $folders) {
    $null = New-Item -ItemType Directory -Path (Join-Path $fixturePath $folder) -Force
}

$old = [DateTime]::UtcNow.AddDays(-240)
$recent = [DateTime]::UtcNow.AddDays(-5)
function New-DatedFile([string]$RelativePath, [datetime]$Created, [datetime]$Modified, [datetime]$Accessed) {
    $path = Join-Path $fixturePath $RelativePath
    [IO.File]::WriteAllBytes($path, [byte[]]::new(8192))
    [IO.File]::SetCreationTimeUtc($path, $Created)
    [IO.File]::SetLastWriteTimeUtc($path, $Modified)
    [IO.File]::SetLastAccessTimeUtc($path, $Accessed)
}

New-DatedFile 'review\stale.bin' $old $old $old
New-DatedFile 'keep-extra\stale.bin' $old $old $old
New-DatedFile 'keep\nested\excluded.bin' $old $old $old
New-DatedFile 'recent\opened.bin' $old $old $recent
New-DatedFile 'recent\changed.bin' $old $recent $old
New-DatedFile 'recent\copied.bin' $recent $old $old
New-DatedFile 'hidden-child\hidden.bin' $old $old $old
[IO.File]::SetAttributes((Join-Path $fixturePath 'hidden-child\hidden.bin'), [IO.FileAttributes]::Hidden)

$marker = Join-Path $fixturePath '.dabeasto-test-fixture'
[IO.File]::WriteAllText($marker, 'DaBeasto synthetic storage cleanup fixture.')
[IO.File]::SetAttributes($marker, [IO.FileAttributes]::Hidden)
$fixturePath
