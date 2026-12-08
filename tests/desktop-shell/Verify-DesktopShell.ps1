[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [Windows.Window]$Window
)

$ErrorActionPreference = 'Stop'

function Assert-Shell([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}

function Invoke-ShellButton([Windows.Controls.Button]$Button) {
    $Button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
}

function Assert-InformationalView([Windows.DependencyObject]$View) {
    $nodes = [Collections.Generic.Stack[Windows.DependencyObject]]::new()
    $nodes.Push($View)
    while ($nodes.Count -gt 0) {
        $node = $nodes.Pop()
        if ($node -is [Windows.Controls.Primitives.ButtonBase] -or
            $node -is [Windows.Documents.Hyperlink] -or
            $node -is [Windows.Controls.Primitives.TextBoxBase]) {
            throw 'A Coming soon view exposes an action or setting.'
        }
        foreach ($child in [Windows.LogicalTreeHelper]::GetChildren($node)) {
            if ($child -is [Windows.DependencyObject]) { $nodes.Push($child) }
        }
    }
}

$destinations = @(
    @{ Id = 'StorageCleanup'; Title = 'Storage Cleanup'; Sprints = '' }
    @{ Id = 'WorkMode'; Title = 'Work Mode'; Sprints = '0,1' }
    @{ Id = 'GameMode'; Title = 'Game Mode'; Sprints = '2' }
    @{ Id = 'AppLibrary'; Title = 'App Library'; Sprints = '3,4' }
    @{ Id = 'CatalogDownloads'; Title = 'Catalog & Downloads'; Sprints = '5,6' }
    @{ Id = 'Network'; Title = 'Network'; Sprints = '9,10' }
    @{ Id = 'AdvancedTools'; Title = 'Advanced Tools'; Sprints = '7,8' }
)
$navigation = $Window.FindName('ModuleNavigation')
$moduleHost = $Window.FindName('ModuleHost')
$modalHost = $Window.FindName('ModalHost')
$overlay = $Window.FindName('ModalOverlay')
$client = [Windows.FrameworkElement]$Window.Content
$originalClientSize = $client.RenderSize

Assert-Shell ($navigation.Items.Count -eq $destinations.Count -and $navigation.SelectedIndex -eq 0) 'The shell must list seven destinations and start on Storage Cleanup.'
$storage = $moduleHost.Content
Assert-Shell ($storage.Name -eq 'StorageWorkspace') 'Storage Cleanup did not open the working storage view.'
$scope = $storage.FindName('ScopePath').Text
$candidates = $storage.FindName('Candidates')
$counts = $storage.FindName('SelectedCounts')
$delete = $storage.FindName('DeleteSelected')
Assert-Shell ($candidates.Items.Count -eq 3 -and $counts.Text -eq '2 files · 1 empty folder') 'Run shell verification after scanning a clean synthetic fixture.'
$firstFile = $candidates.Items | Where-Object { !$_.Item.IsEmptyFolder } | Select-Object -First 1
$firstFile.IsSelected = $false

try {
    for ($i = 0; $i -lt $destinations.Count; $i++) {
        $expected = $destinations[$i]
        $destination = $navigation.Items[$i]
        Assert-Shell ($destination.Id.ToString() -ceq $expected.Id -and $destination.Title -ceq $expected.Title) "Wrong destination ID or label at index $i."
        if ($i -eq 0) { continue }

        $navigation.SelectedIndex = $i
        $future = $moduleHost.Content
        $sprints = $future.FindName('ComingSoonSprints').Text
        $sprintNumbers = @([regex]::Matches($sprints, '\d+') | ForEach-Object Value) -join ','
        $capabilities = $future.FindName('ComingSoonCapabilities')
        Assert-Shell ($future.FindName('ComingSoonTitle').Text -ceq $expected.Title -and
            $future.FindName('ComingSoonStatus').Text -ceq 'Coming soon' -and
            $sprintNumbers -eq $expected.Sprints -and $capabilities.Items.Count -ge 2) "$($expected.Title) did not show its label, status, sprint window, and capabilities."
        Assert-InformationalView $future
    }

    $navigation.SelectedIndex = 0
    Assert-Shell ([object]::ReferenceEquals($moduleHost.Content, $storage) -and
        $storage.FindName('ScopePath').Text -eq $scope -and $candidates.Items.Count -eq 3 -and
        $counts.Text -eq '1 file · 1 empty folder' -and !$firstFile.IsSelected) 'Visiting upcoming destinations reset the storage workspace or selection.'
    Assert-Shell (@($candidates.Items | Where-Object { !(Test-Path -LiteralPath $_.Path) }).Count -eq 0) 'Navigating to an upcoming destination changed a synthetic file.'

    foreach ($size in @([Windows.Size]::new(1100, 680), [Windows.Size]::new(1920, 1040))) {
        $client.Measure($size)
        $client.Arrange([Windows.Rect]::new($size))
        $navigationOrigin = $navigation.TranslatePoint([Windows.Point]::new(0, 0), $client)
        $hostOrigin = $moduleHost.TranslatePoint([Windows.Point]::new(0, 0), $client)
        $deleteOrigin = $delete.TranslatePoint([Windows.Point]::new(0, 0), $client)
        Assert-Shell ($navigation.ActualWidth -gt 100 -and $moduleHost.ActualWidth -gt 650 -and
            $navigationOrigin.X + $navigation.ActualWidth -le $hostOrigin.X + 1 -and
            $delete.ActualHeight -ge 30 -and $deleteOrigin.X + $delete.ActualWidth -le $size.Width + 1 -and
            $deleteOrigin.Y + $delete.ActualHeight -le $size.Height + 1) "The sidebar, module host, and cleanup action did not fit at $size."
    }

    Invoke-ShellButton $delete
    Assert-Shell (!$navigation.IsEnabled -and $overlay.Visibility -eq [Windows.Visibility]::Visible) 'The cleanup alert did not disable the sidebar.'
    $client.Measure([Windows.Size]::new(1100, 680))
    $client.Arrange([Windows.Rect]::new(0, 0, 1100, 680))
    $client.UpdateLayout()
    $sidebarPoint = $navigation.TranslatePoint([Windows.Point]::new(5, 5), $client)
    $hit = [Windows.Media.VisualTreeHelper]::HitTest($client, $sidebarPoint)
    Assert-Shell ($hit.VisualHit -eq $overlay) 'The cleanup scrim did not intercept the sidebar.'
    $confirmation = $modalHost.Content
    $center = $confirmation.TranslatePoint([Windows.Point]::new($confirmation.ActualWidth / 2, $confirmation.ActualHeight / 2), $client)
    Assert-Shell ($confirmation.ActualWidth -gt 0 -and $overlay.ActualWidth -eq $client.ActualWidth -and
        $overlay.ActualHeight -eq $client.ActualHeight -and [Math]::Abs($center.X - $client.ActualWidth / 2) -lt 1 -and
        [Math]::Abs($center.Y - $client.ActualHeight / 2) -lt 1) 'The confirmation is not centered over the full client area.'
    $navigation.SelectedIndex = 1
    Assert-Shell ($navigation.SelectedIndex -eq 0 -and [object]::ReferenceEquals($moduleHost.Content, $storage)) 'The current destination changed during the cleanup confirmation.'
}
finally {
    if ($overlay.Visibility -eq [Windows.Visibility]::Visible) {
        Invoke-ShellButton ($modalHost.Content.FindName('CancelConfirmation'))
    }
    $navigation.SelectedIndex = 0
    $firstFile.IsSelected = $true
    $client.Measure($originalClientSize)
    $client.Arrange([Windows.Rect]::new($originalClientSize))
    $client.UpdateLayout()
}

Assert-Shell ($navigation.IsEnabled -and $overlay.Visibility -eq [Windows.Visibility]::Collapsed -and
    $counts.Text -eq '2 files · 1 empty folder') 'Closing the alert did not restore navigation and the original selection.'
Write-Output 'PASS. Desktop destinations, roadmap content, workspace retention, minimum and maximized layouts, and modal sidebar isolation.'
