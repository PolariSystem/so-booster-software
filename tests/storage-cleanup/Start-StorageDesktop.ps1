[CmdletBinding()]
param(
    [switch]$TestFixture,
    [switch]$VerifyLayout
)

$ErrorActionPreference = 'Stop'
if (!$IsWindows -or [Threading.Thread]::CurrentThread.GetApartmentState() -ne 'STA') {
    throw 'Run this launcher on Windows with pwsh -NoProfile -Sta -File.'
}

$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$library = Join-Path $repo 'src/DaBeasto.Storage'
$desktop = Join-Path $repo 'src/DaBeasto.Storage.Desktop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml
$desktopReferences = @(
    [Windows.Window].Assembly.Location
    [Windows.Media.Visual].Assembly.Location
    [Windows.Threading.Dispatcher].Assembly.Location
    [System.Xaml.XamlReader].Assembly.Location
)
$desktopNames = $desktopReferences | ForEach-Object { [IO.Path]::GetFileName($_) }
$references = @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' -File |
    Where-Object { $_.Name -notin $desktopNames } | ForEach-Object FullName) + $desktopReferences
$sources = Get-ChildItem -LiteralPath $library, $desktop -Filter '*.cs' -File | ForEach-Object FullName
Add-Type -Path $sources -ReferencedAssemblies $references -CompilerOptions '/nullable:enable'

$readLayout = [Func[string,string]]{
    param($name)
    Get-Content -LiteralPath (Join-Path $desktop $name) -Raw
}
$fixture = $null
$exclusion = $null
if ($TestFixture -or $VerifyLayout) {
    $fixture = & (Join-Path $PSScriptRoot 'New-Fixture.ps1')
    $exclusion = Join-Path $fixture 'keep'
}

if (!$VerifyLayout) {
    exit [DaBeasto.Storage.Desktop.Program]::Run($readLayout, $fixture, $exclusion)
}

$window = [DaBeasto.Storage.Desktop.Program]::CreateWindow($readLayout, $fixture, $exclusion)
$confirmation = $window.FindName('ModalOverlay')
$modalHost = $window.FindName('ModalHost')
$desktopSurface = $window.FindName('DesktopSurface')
$workspace = $window.FindName('ModuleHost').Content
$surface = [Windows.FrameworkElement]$window.Content
if ($window.MinWidth -ne 1100 -or $window.MinHeight -ne 680 -or
    $workspace.Name -ne 'StorageWorkspace' -or $confirmation.Visibility -ne [Windows.Visibility]::Collapsed) {
    throw 'The main window or confirmation layout did not initialize as expected.'
}

function Invoke-DesktopButton([string]$Name, $Scope = $workspace) {
    $Scope.FindName($Name).RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
}

function Wait-DesktopOperation {
    $loop = [Windows.Threading.DispatcherFrame]::new()
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $timer = [Windows.Threading.DispatcherTimer]::new()
    $timer.Interval = [TimeSpan]::FromMilliseconds(30)
    $timer.Add_Tick({
        if ($scan.IsEnabled -or $watch.Elapsed.TotalSeconds -ge 15) { $loop.Continue = $false }
    })
    $timer.Start()
    try { [Windows.Threading.Dispatcher]::PushFrame($loop) }
    finally { $timer.Stop() }
    if (!$scan.IsEnabled) { throw "The operation did not finish. $($status.Text)" }
}

$dispatcher = [Windows.Threading.Dispatcher]::CurrentDispatcher
$previousContext = [Threading.SynchronizationContext]::Current
[Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($dispatcher))
try {
    $status = $workspace.FindName('Status')
    $scan = $workspace.FindName('Scan')
    $size = [Windows.Size]::new(1100, 680)
    $surface.Measure($size)
    $surface.Arrange([Windows.Rect]::new($size))
    Invoke-DesktopButton 'Scan'
    Wait-DesktopOperation

    $counts = $workspace.FindName('SelectedCounts')
    $candidates = $workspace.FindName('Candidates')
    $deleteButton = $workspace.FindName('DeleteSelected')
    if ($status.Text -notlike 'Scan complete*' -or $counts.Text -ne '2 files · 1 empty folder' -or
        $candidates.Items.Count -ne 3 -or !$deleteButton.IsEnabled) {
        throw "The desktop scan did not reach the expected preview. $($status.Text)"
    }
    & (Join-Path $repo 'tests/desktop-shell/Verify-DesktopShell.ps1') -Window $window
    Invoke-DesktopButton 'DeleteSelected'
    $dialog = $modalHost.Content
    if ($confirmation.Visibility -ne [Windows.Visibility]::Visible -or $desktopSurface.IsEnabled -or $scan.IsEnabled -or
        $dialog.FindName('ConfirmationScope').Text -ne $fixture -or
        $dialog.FindName('ConfirmationSelection').Text -notlike '2 files · 1 empty folder · Estimated space:*' -or
        @($candidates.Items | Where-Object { !(Test-Path -LiteralPath $_.Path) }).Count -ne 0) {
        throw "Invalid alert state. Overlay: $($confirmation.Visibility). Desktop enabled: $($desktopSurface.IsEnabled). Scan enabled: $($scan.IsEnabled). Selection: $($dialog.FindName('ConfirmationSelection').Text)."
    }
    foreach ($size in @([Windows.Size]::new(1100, 680), [Windows.Size]::new(1920, 1040))) {
        $surface.Measure($size)
        $surface.Arrange([Windows.Rect]::new($size))
        $surface.UpdateLayout()
        if ($workspace.ActualWidth -gt 1560 -or $candidates.ActualWidth -lt 590 -or $candidates.ActualHeight -lt 200) {
            throw "The storage layout did not fit at $size."
        }
        $center = $dialog.TranslatePoint([Windows.Point]::new($dialog.ActualWidth / 2, $dialog.ActualHeight / 2), $surface)
        if ($confirmation.ActualWidth -ne $surface.ActualWidth -or $confirmation.ActualHeight -ne $surface.ActualHeight -or
            [Math]::Abs($center.X - $surface.ActualWidth / 2) -gt 1 -or
            [Math]::Abs($center.Y - $surface.ActualHeight / 2) -gt 1) {
            throw "The alert was not centered over the full workspace at $size. Center: $center. Dialog: $($dialog.ActualWidth)x$($dialog.ActualHeight)."
        }
        $outsideDialog = [Windows.Media.VisualTreeHelper]::HitTest($surface, [Windows.Point]::new(5,5))
        if ($outsideDialog.VisualHit -ne $confirmation) {
            throw "The area outside the dialog is not covered by the overlay at $size."
        }
    }
    if ([Windows.Input.KeyboardNavigation]::GetTabNavigation($confirmation) -ne 'Cycle' -or
        [Windows.Input.FocusManager]::GetFocusedElement($confirmation) -ne $dialog.FindName('CancelConfirmation')) {
        throw 'The confirmation did not keep keyboard navigation in the alert and default focus on Cancel.'
    }
    Invoke-DesktopButton 'CancelConfirmation' $dialog
    if ($confirmation.Visibility -ne [Windows.Visibility]::Collapsed -or !$desktopSurface.IsEnabled -or
        $counts.Text -ne '2 files · 1 empty folder') {
        throw 'Cancelling did not leave the selection available.'
    }

    Invoke-DesktopButton 'DeleteSelected'
    $firstFile = $candidates.Items | Where-Object { !$_.Item.IsEmptyFolder } | Select-Object -First 1
    $firstFile.IsSelected = $false
    Invoke-DesktopButton 'ConfirmDeletion' $dialog
    if ($counts.Text -ne '1 file · 1 empty folder' -or $confirmation.Visibility -ne [Windows.Visibility]::Collapsed -or
        @($candidates.Items | Where-Object { !(Test-Path -LiteralPath $_.Path) }).Count -ne 0) {
        throw 'Editing the selection did not invalidate the pending confirmation.'
    }
    Invoke-DesktopButton 'ClearSelection'
    if ($deleteButton.IsEnabled) { throw 'Cleanup can be opened with no selection.' }
    Invoke-DesktopButton 'RestoreSelection'
    if (!$deleteButton.IsEnabled) { throw 'Automatic selection was not restored.' }
    Invoke-DesktopButton 'DeleteSelected'
    $workspace.FindName('AgeDays').Text = '181'
    if ($deleteButton.IsEnabled -or $candidates.Items.Count -ne 0 -or $confirmation.Visibility -ne [Windows.Visibility]::Collapsed) {
        throw 'Changing the scope did not invalidate the preview and confirmation.'
    }

    $lockedPath = Join-Path $fixture 'keep-extra\stale.bin'
    $previousAccess = [IO.File]::GetLastAccessTimeUtc($lockedPath)
    $sharing = [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete
    $heldFile = [IO.File]::Open($lockedPath, [IO.FileMode]::Open, [IO.FileAccess]::Read, $sharing)
    try {
        Invoke-DesktopButton 'Scan'
        Wait-DesktopOperation
        if ($status.Text -notlike 'Scan complete*' -or $candidates.Items.Path -contains $lockedPath) {
            throw 'The normal desktop scan included an open file.'
        }
        $workspace.FindName('DeepScan').IsChecked = $true
        if ($candidates.Items.Count -ne 0) { throw 'Changing scan mode did not invalidate the candidate list.' }
        Invoke-DesktopButton 'Scan'
        Wait-DesktopOperation
        $red = $candidates.Items | Where-Object Path -eq $lockedPath
        $green = $candidates.Items | Where-Object { $_.Item.CanDelete -and !$_.Item.IsEmptyFolder }
        if ($red.Highlight -ne 'Risk' -or $red.SafetyLabel -ne 'In use' -or $red.CanDelete -or
            $green.Highlight -ne 'Eligible' -or $counts.Text -ne '1 file · 1 empty folder') {
            throw "The deep scan did not distinguish the eligible and locked candidates. $($status.Text)"
        }
        $size = [Windows.Size]::new(1100, 680)
        $surface.Measure($size)
        $surface.Arrange([Windows.Rect]::new($size))
        $candidates.UpdateLayout()
        $riskRow = $candidates.ItemContainerGenerator.ContainerFromItem($red)
        $eligibleRow = $candidates.ItemContainerGenerator.ContainerFromItem($green)
        if ("$($riskRow.Background)" -ne '#FFFAE7E7' -or "$($eligibleRow.Background)" -ne '#FFE7F4E9') {
            throw "Incorrect deep scan row colors. Risk: $($riskRow.Background). Eligible: $($eligibleRow.Background)."
        }
        $red.IsSelected = $true
        if ($red.IsSelected) { throw 'A risk item was added to the removal selection.' }
    }
    finally {
        $heldFile.Dispose()
        [IO.File]::SetLastAccessTimeUtc($lockedPath, $previousAccess)
    }
    $workspace.FindName('DeepScan').IsChecked = $false
    Invoke-DesktopButton 'Scan'
    Wait-DesktopOperation
    if ($status.Text -notlike 'Scan complete*' -or $candidates.Items.Count -ne 3) { throw "Rescan failed. $($status.Text)" }
    Invoke-DesktopButton 'ClearSelection'
    $one = $candidates.Items | Where-Object { !$_.Item.IsEmptyFolder } | Select-Object -First 1
    $otherPaths = @($candidates.Items | Where-Object Path -ne $one.Path | ForEach-Object Path)
    $one.IsSelected = $true
    Invoke-DesktopButton 'DeleteSelected'
    Invoke-DesktopButton 'ConfirmDeletion' $modalHost.Content
    Wait-DesktopOperation
    $results = $workspace.FindName('Results')
    if ($results.Items.Count -ne 1 -or $results.Items[0].Outcome.ToString() -ne 'Deleted' -or
        $results.Items[0].Path -ne $one.Path -or (Test-Path -LiteralPath $one.Path) -or
        @($otherPaths | Where-Object { !(Test-Path -LiteralPath $_) }).Count -ne 0) {
        throw "The single confirmation did not delete exactly the selected synthetic file. $($status.Text)"
    }
}
finally {
    [Threading.SynchronizationContext]::SetSynchronizationContext($previousContext)
}
Write-Output 'PASS. WPF standard and deep scan, risk colors, centered modal alert, cancellation, invalidation, and exact synthetic deletion. No window was opened.'
