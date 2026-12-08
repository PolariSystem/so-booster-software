using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using DaBeasto.Storage;
using Microsoft.Win32;

namespace DaBeasto.Storage.Desktop;

internal sealed class StorageWorkspace
{
    private readonly Window window;
    private readonly DesktopShell shell;
    private readonly FrameworkElement workspace;
    private readonly FrameworkElement confirmation;
    private readonly ObservableCollection<string> exceptions = new();
    private StorageScanReview? review;
    private StorageCleanupPlan? pendingCleanup;
    private CandidateRow[] rows = [];
    private CancellationTokenSource? activeOperation;
    private bool updatingSelection;
    private bool refreshingDrives;

    internal StorageWorkspace(Window window, DesktopShell shell, FrameworkElement workspace,
        FrameworkElement confirmation, string? initialFolder, string? initialException)
    {
        this.window = window;
        this.shell = shell;
        this.workspace = workspace;
        this.confirmation = confirmation;
        Control<TextBox>("ScopePath").Text = initialFolder ?? "";
        Control<TextBox>("AgeDays").Text = StorageScan.DefaultMinimumAgeDays.ToString(CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(initialException))
            exceptions.Add(initialException);
        Control<ListBox>("Exceptions").ItemsSource = exceptions;

        window.Loaded += async (_, _) => await LoadDrives();
        window.Closing += (_, closing) =>
        {
            if (activeOperation is null)
                return;
            closing.Cancel = true;
            CancelOperation();
        };
        Control<Button>("RefreshDrives").Click += async (_, _) => await LoadDrives();
        Control<ComboBox>("DriveList").SelectionChanged += (_, _) =>
        {
            if (Control<ComboBox>("DriveList").SelectedItem is DriveChoice drive)
                Control<TextBox>("ScopePath").Text = drive.Volume.Root;
        };
        Control<Button>("Browse").Click += (_, _) =>
        {
            if (BrowseFolder("Select a folder to scan") is { } folder)
                Control<TextBox>("ScopePath").Text = folder;
        };
        Control<TextBox>("ScopePath").TextChanged += (_, _) => OnScopeChanged();
        Control<TextBox>("AgeDays").TextChanged += (_, _) => OnScopeChanged();
        Control<CheckBox>("DeepScan").Checked += (_, _) => OnScopeChanged();
        Control<CheckBox>("DeepScan").Unchecked += (_, _) => OnScopeChanged();
        Control<Button>("AddException").Click += (_, _) => AddException();
        Control<Button>("RemoveException").Click += (_, _) =>
        {
            if (Control<ListBox>("Exceptions").SelectedItem is string path)
                exceptions.Remove(path);
        };
        Control<ListBox>("Exceptions").SelectionChanged += (_, _) => UpdateControls();
        exceptions.CollectionChanged += (_, _) => OnScopeChanged();
        Control<Button>("Scan").Click += async (_, _) => await Scan();
        Control<Button>("CancelOperation").Click += (_, _) => CancelOperation();
        Control<Button>("RestoreSelection").Click += (_, _) => SetSelection(restore: true);
        Control<Button>("ClearSelection").Click += (_, _) => SetSelection(restore: false);
        Control<Button>("DeleteSelected").Click += (_, _) => ShowCleanupConfirmation();
        ConfirmationControl<Button>("CancelConfirmation").Click += (_, _) => CancelCleanupConfirmation();
        ConfirmationControl<Button>("ConfirmDeletion").Click += async (_, _) => await ApplyConfirmedCleanup();

        SetStatus(initialFolder is null ? "Choose a drive or folder to start." : "Ready to scan the selected folder.");
        UpdateControls();
    }

    private async Task LoadDrives()
    {
        if (refreshingDrives)
            return;
        refreshingDrives = true;
        Control<Button>("RefreshDrives").IsEnabled = false;
        try
        {
            var drives = await Task.Run(() => WindowsStorage.GetVolumes().Select(volume => new DriveChoice(volume)).ToArray());
            Control<ComboBox>("DriveList").ItemsSource = drives;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            if (activeOperation is null)
                SetStatus($"Drive list unavailable. Browse to a folder to continue. {error.Message}");
        }
        finally
        {
            refreshingDrives = false;
            Control<Button>("RefreshDrives").IsEnabled = true;
        }
    }

    private async Task Scan()
    {
        var scope = Control<TextBox>("ScopePath").Text.Trim();
        if (scope.Length == 0 || !int.TryParse(Control<TextBox>("AgeDays").Text, out var days) || days is < 1 or > 36500)
        {
            SetStatus("Choose a folder or drive and enter a minimum age from 1 to 36500 days.");
            return;
        }
        var ignored = exceptions.ToArray();
        var mode = Control<CheckBox>("DeepScan").IsChecked == true ? StorageScanMode.Deep : StorageScanMode.Standard;
        ClearReview();
        Control<TabItem>("ResultsTab").IsEnabled = false;
        Control<DataGrid>("Results").ItemsSource = null;
        Control<TabControl>("WorkspaceTabs").SelectedItem = Control<TabItem>("CandidatesTab");
        await Run("Scanning storage…", async token =>
        {
            review = await Task.Run(() => new StorageScan(scope, days, ignored, mode: mode).CompleteReview(token), token);
            rows = review.Candidates.Select(candidate => new CandidateRow(candidate, mode == StorageScanMode.Deep)).ToArray();
            foreach (var row in rows)
                row.PropertyChanged += OnSelectionChanged;
            Control<DataGrid>("Candidates").ItemsSource = rows;
            var riskSummary = mode == StorageScanMode.Deep ? $" · {rows.Count(row => !row.CanDelete):N0} at risk" : "";
            Control<TextBlock>("SkippedCount").Text = $"{review.SkippedPaths:N0} paths skipped{riskSummary}";
            SetStatus($"Scan complete. {rows.Length:N0} candidates found.");
        });
    }

    private void ShowCleanupConfirmation()
    {
        if (review is null || activeOperation is not null || pendingCleanup is not null)
            return;

        var plan = review.PrepareCleanup(rows.Where(row => row.IsSelected).Select(row => row.Path));
        if (plan.Items.Count == 0)
            return;

        pendingCleanup = plan;
        ConfirmationControl<TextBlock>("ConfirmationScope").Text = plan.Root;
        ConfirmationControl<TextBlock>("ConfirmationSelection").Text = $"{Counts(plan.Selection)} · {DescribeEstimate(plan.Selection)}";
        UpdateSelection();
        shell.ShowModal(confirmation, ConfirmationControl<Button>("CancelConfirmation"), CancelCleanupConfirmation);
    }

    private async Task ApplyConfirmedCleanup()
    {
        if (pendingCleanup is not { } plan || activeOperation is not null)
            return;

        var results = new List<StorageRemovalResult>();
        ClearReview();
        Control<TabItem>("ResultsTab").IsEnabled = true;
        Control<TabControl>("WorkspaceTabs").SelectedItem = Control<TabItem>("ResultsTab");
        Control<DataGrid>("Results").ItemsSource = null;
        await Run("Applying the reviewed cleanup…", async token =>
        {
            var report = await Task.Run(() => plan.Execute(() => true, results.Add, token), token);
            Control<DataGrid>("Results").ItemsSource = results;
            var space = report.ObservedFreeBytesChange is { } change ? FormatBytes(change) : "unavailable";
            SetStatus($"{ReportLabel(report.State)} · {report.Deleted:N0} deleted · {report.Skipped:N0} skipped · " +
                      $"{report.Failed:N0} failed · {report.NotProcessed:N0} unprocessed · Free space change: {space}");
        });
    }

    private void DismissCleanupConfirmation()
    {
        pendingCleanup = null;
        shell.DismissModal(confirmation);
    }

    private void CancelCleanupConfirmation()
    {
        DismissCleanupConfirmation();
        UpdateSelection();
        Control<Button>("DeleteSelected").Focus();
    }

    private async Task Run(string status, Func<CancellationToken, Task> work)
    {
        if (activeOperation is not null)
            return;
        using var source = new CancellationTokenSource();
        activeOperation = source;
        SetStatus(status);
        UpdateControls();
        try { await work(source.Token); }
        catch (OperationCanceledException) { SetStatus("Operation cancelled."); }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            SetStatus(error.Message);
        }
        finally
        {
            activeOperation = null;
            UpdateControls();
        }
    }

    private void OnScopeChanged()
    {
        ClearReview();
        SetStatus("Ready to scan. Review the source and folder exceptions.");
        UpdateControls();
    }

    private void ClearReview()
    {
        DismissCleanupConfirmation();
        review = null;
        foreach (var row in rows)
            row.PropertyChanged -= OnSelectionChanged;
        rows = [];
        Control<DataGrid>("Candidates").ItemsSource = null;
        Control<TextBlock>("SkippedCount").Text = "";
    }

    private string? BrowseFolder(string title)
    {
        var dialog = new OpenFolderDialog { Title = title, Multiselect = false };
        return dialog.ShowDialog(window) == true ? dialog.FolderName : null;
    }

    private void AddException()
    {
        if (BrowseFolder("Select a folder to exclude") is not { } folder)
            return;
        try
        {
            folder = StorageScan.NormalizeDrivePath(folder);
            if (!exceptions.Contains(folder, StringComparer.OrdinalIgnoreCase))
                exceptions.Add(folder);
        }
        catch (ArgumentException error) { SetStatus(error.Message); }
    }

    private void SetSelection(bool restore)
    {
        updatingSelection = true;
        foreach (var row in rows)
            row.IsSelected = restore && row.Item.Preselected;
        updatingSelection = false;
        OnSelectionEdited();
    }

    private void OnSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!updatingSelection)
            OnSelectionEdited();
    }

    private void OnSelectionEdited()
    {
        DismissCleanupConfirmation();
        UpdateSelection();
    }

    private void UpdateControls()
    {
        var busy = activeOperation is not null;
        Control<GroupBox>("ScopePanel").IsEnabled = !busy;
        Control<Button>("Scan").IsEnabled = !busy;
        Control<Button>("CancelOperation").IsEnabled = busy && activeOperation?.IsCancellationRequested == false;
        Control<Button>("AddException").IsEnabled = !busy;
        Control<Button>("RemoveException").IsEnabled = !busy && Control<ListBox>("Exceptions").SelectedItem is not null;
        Control<Button>("RestoreSelection").IsEnabled = !busy && rows.Length != 0;
        Control<Button>("ClearSelection").IsEnabled = !busy && rows.Length != 0;
        Control<DataGrid>("Candidates").IsEnabled = !busy;
        var progress = Control<ProgressBar>("Progress");
        progress.IsIndeterminate = busy;
        progress.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        var selection = StorageSelection.Summarize(rows.Where(row => row.IsSelected).Select(row => row.Item));
        Control<TextBlock>("SelectedCounts").Text = Counts(selection);
        Control<TextBlock>("SelectedSize").Text = DescribeEstimate(selection);
        Control<Button>("DeleteSelected").IsEnabled = activeOperation is null && pendingCleanup is null && review is not null &&
            selection.SelectedFiles + selection.SelectedEmptyFolders > 0;
    }

    private void CancelOperation()
    {
        activeOperation?.Cancel();
        SetStatus("Cancelling…");
        UpdateControls();
    }

    private T Control<T>(string name) where T : FrameworkElement => (T)workspace.FindName(name);
    private T ConfirmationControl<T>(string name) where T : FrameworkElement => (T)confirmation.FindName(name);
    private void SetStatus(string text) => Control<TextBlock>("Status").Text = text;
    private static string Counts(StorageSelection selection) =>
        $"{selection.SelectedFiles:N0} {(selection.SelectedFiles == 1 ? "file" : "files")} · " +
        $"{selection.SelectedEmptyFolders:N0} empty {(selection.SelectedEmptyFolders == 1 ? "folder" : "folders")}";

    private static string DescribeEstimate(StorageSelection selection) =>
        $"Estimated space: {FormatBytes(selection.KnownEstimatedReclaimableBytes)}" +
        (selection.FilesWithUnknownEstimate == 0 ? "" : $" · {selection.FilesWithUnknownEstimate:N0} without an estimate");

    private static string ReportLabel(StorageCleanupState state) => state switch
    {
        StorageCleanupState.Cancelled => "Cleanup cancelled",
        StorageCleanupState.Declined => "Cleanup declined",
        StorageCleanupState.VolumeChanged => "Volume changed. Scan again",
        _ => "Cleanup complete",
    };

    private static string FormatBytes(long bytes)
    {
        var value = (double)bytes;
        string[] units = ["B", "KiB", "MiB", "GiB", "TiB", "PiB"];
        var unit = 0;
        while (Math.Abs(value) >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value:0.##} {units[unit]}";
    }

    private sealed record DriveChoice(StorageVolume Volume)
    {
        public override string ToString() =>
            $"{Volume.Root} {Volume.Label ?? Volume.Type.ToString()}{(Volume.IsReady ? "" : " (unavailable)")}";
    }

    private sealed class CandidateRow(StorageCandidate item, bool showRisk) : INotifyPropertyChanged
    {
        private bool selected = item.Preselected;
        public StorageCandidate Item => item;
        public string Path => Item.Path;
        public bool CanDelete => Item.CanDelete;
        public string Highlight => showRisk ? (CanDelete ? "Eligible" : "Risk") : "";
        public string SafetyLabel => Item.Status switch
        {
            StorageCandidateStatus.InUse => "In use",
            StorageCandidateStatus.Unverified => "Unverified",
            _ => "Eligible",
        };
        public string Reason => Item.Reason;
        public string Modified => Item.ModifiedUtc?.ToLocalTime().ToString("yyyy-MM-dd") ?? "—";
        public string Estimate => Item.EstimatedReclaimableBytes is { } bytes ? FormatBytes(bytes) : "Unknown";
        public bool IsSelected
        {
            get => selected;
            set
            {
                if (selected == value || (value && !CanDelete))
                    return;
                selected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
