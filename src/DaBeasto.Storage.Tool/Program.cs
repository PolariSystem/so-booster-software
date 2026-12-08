using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using DaBeasto.Storage;

namespace DaBeasto.Storage.Tool;

public static class Program
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 0 || (args.Length == 1 && args[0] == "--help"))
        {
            Console.WriteLine("Commands: volumes | scan <drive-or-folder> [--deep] [--days N] [--exclude <absolute-folder>]...");
            Console.WriteLine("clean <drive-or-folder> [--deep] [--days N] [--exclude <absolute-folder>] [--only <absolute-item>] [--keep <absolute-item>]");
            return args.Length == 0 ? 2 : 0;
        }

        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler onCancel = (_, e) =>
        {
            e.Cancel = true;
            cancellation.Cancel();
        };
        Console.CancelKeyPress += onCancel;
        try
        {
            if (args is ["volumes"])
            {
                foreach (var volume in WindowsStorage.GetVolumes())
                    Write(new { type = "volume", volume });
            }
            else if (args is ["scan", var root, .. var options])
            {
                Scan(CreateScan(root, options, false).Scan, cancellation.Token);
            }
            else if (args is ["clean", var cleanupRoot, .. var cleanupOptions])
            {
                return Clean(cleanupRoot, cleanupOptions, cancellation.Token);
            }
            else
            {
                throw new ArgumentException("Use 'volumes', 'scan <drive-or-folder>' or 'clean <drive-or-folder>'.");
            }
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Scan cancelled. Discard its incomplete selection.");
            return 130;
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException or PlatformNotSupportedException or InvalidOperationException)
        {
            Console.Error.WriteLine(error.Message);
            return 2;
        }
        finally
        {
            Console.CancelKeyPress -= onCancel;
        }
    }

    private static (StorageScan Scan, HashSet<string> Only, HashSet<string> Keep) CreateScan(
        string root, string[] options, bool cleanup)
    {
        var days = StorageScan.DefaultMinimumAgeDays;
        var excluded = new List<string>();
        var only = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mode = StorageScanMode.Standard;
        for (var i = 0; i < options.Length;)
        {
            var option = options[i++];
            if (option == "--deep")
            {
                mode = StorageScanMode.Deep;
                continue;
            }
            if (cleanup && option == "--permanent")
                continue;
            if (i == options.Length || options[i].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"Missing value for {option}.");
            var value = options[i++];
            switch (option)
            {
                case "--days":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out days))
                        throw new ArgumentException("--days requires a positive whole number.");
                    break;
                case "--exclude": excluded.Add(value); break;
                case "--only" when cleanup: only.Add(StorageScan.NormalizeDrivePath(value)); break;
                case "--keep" when cleanup: keep.Add(StorageScan.NormalizeDrivePath(value)); break;
                default: throw new ArgumentException($"Unknown option: {option}.");
            }
        }
        if (only.Overlaps(keep))
            throw new ArgumentException("The same item cannot be passed to --only and --keep.");
        return (new StorageScan(root, days, excluded, mode: mode), only, keep);
    }

    private static void Scan(StorageScan scan, CancellationToken token)
    {
        Write(new { type = "scan", scan.Root, scan.VolumeId, scan.CutoffUtc, scan.Mode });
        var selection = new StorageSelection();
        long skippedPaths = 0;
        long reviewOnly = 0;
        long riskItems = 0;
        foreach (var finding in scan.Enumerate(token))
        {
            if (finding is StorageFinding.Candidate candidate)
            {
                Write(new { type = "candidate", candidate.Item });
                if (candidate.Item.Preselected)
                    selection = selection.Include(candidate.Item);
                else
                    reviewOnly++;
                if (!candidate.Item.CanDelete)
                    riskItems++;
            }
            else if (finding is StorageFinding.Skipped skipped)
            {
                Write(new { type = "skipped", skipped.Path, skipped.Reason });
                skippedPaths++;
            }
        }
        Write(new { type = "summary", selection, reviewOnly, riskItems, skippedPaths });
    }

    private static int Clean(string root, string[] options, CancellationToken token)
    {
        if (Console.IsInputRedirected)
            throw new InvalidOperationException("Cleanup must be confirmed in an interactive console.");
        var (scan, only, keep) = CreateScan(root, options, true);
        var plan = scan.PrepareCleanup(item =>
            !keep.Remove(item.Path) && (only.Count == 0 ? item.Preselected : only.Contains(item.Path)), token);
        if (only.Count > 0 && (only.Count != plan.Items.Count || !only.SetEquals(plan.Items.Select(item => item.Path))))
            throw new ArgumentException("At least one --only item did not qualify in the new scan. Review the scan first.");
        if (keep.Count > 0)
            throw new ArgumentException("At least one --keep item was not found in the new candidates. Review the scan first.");

        foreach (var item in plan.Items)
            Write(new { type = "cleanupItem", item, disposition = "PermanentDelete" });
        Write(new { type = "cleanupPreview", plan.Root, plan.VolumeId, plan.Selection });
        var report = plan.Execute(() =>
        {
            var files = plan.Selection.SelectedFiles;
            var folders = plan.Selection.SelectedEmptyFolders;
            Console.Error.WriteLine($"Permanently delete {files} {(files == 1 ? "file" : "files")} and " +
                $"{folders} empty {(folders == 1 ? "folder" : "folders")} on {plan.Drive}. This cannot be undone.");
            Console.Error.Write("Press Y to delete permanently, or any other key to cancel: ");
            var key = Console.ReadKey(intercept: true);
            Console.Error.WriteLine();
            return key.Key == ConsoleKey.Y && (key.Modifiers & (ConsoleModifiers.Control | ConsoleModifiers.Alt)) == 0;
        }, result => Write(new { type = "cleanupResult", result }), token);
        Write(new { type = "cleanupSummary", report });
        return report.State switch
        {
            StorageCleanupState.Cancelled => 130,
            StorageCleanupState.VolumeChanged => 2,
            StorageCleanupState.Completed when report.Failed != 0 || report.Skipped != 0 => 1,
            _ => 0,
        };
    }

    private static void Write<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value, Json));
}
