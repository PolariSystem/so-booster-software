using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DaBeasto.Storage;

public enum StorageCleanupState { Completed, Declined, Cancelled, VolumeChanged }
public enum StorageRemovalOutcome { Deleted, Skipped, Failed }

public sealed record StorageRemovalResult(string Path, StorageRemovalOutcome Outcome, string? Detail);
public sealed record StorageCleanupReport(
    StorageCleanupState State, int Deleted, int Skipped, int Failed, int NotProcessed,
    long? FreeBytesBefore, long? FreeBytesAfter)
{
    public long? ObservedFreeBytesChange => FreeBytesAfter - FreeBytesBefore;
}

public sealed class StorageCleanupPlan
{
    private readonly StorageScan scan;
    private readonly string drive;
    private int started;

    internal StorageCleanupPlan(StorageScan scan, StorageCandidate[] selected)
    {
        this.scan = scan;
        drive = Path.GetPathRoot(scan.Root)!;
        Items = Array.AsReadOnly(selected);
        Selection = StorageSelection.Summarize(selected);
    }

    public string Root => scan.Root;
    public string VolumeId => scan.VolumeId;
    public string Drive => drive;
    public IReadOnlyList<StorageCandidate> Items { get; }
    public StorageSelection Selection { get; }

    public StorageCleanupReport Execute(Func<bool> confirm,
        Action<StorageRemovalResult>? onItem = null, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(confirm);
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Storage cleanup requires Windows.");
        if (Interlocked.Exchange(ref started, 1) != 0)
            throw new InvalidOperationException("Prepare a new review before retrying a cleanup.");
        if (Items.Count == 0)
            return EmptyReport(StorageCleanupState.Completed);
        if (cancellation.IsCancellationRequested)
            return EmptyReport(StorageCleanupState.Cancelled);
        if (!VolumeStillMounted())
            return EmptyReport(StorageCleanupState.VolumeChanged);

        if (!confirm() || cancellation.IsCancellationRequested)
            return EmptyReport(cancellation.IsCancellationRequested ? StorageCleanupState.Cancelled : StorageCleanupState.Declined);

        return Apply(onItem, cancellation);
    }

    private StorageCleanupReport Apply(Action<StorageRemovalResult>? onItem, CancellationToken cancellation)
    {
        int deleted = 0, skipped = 0, failed = 0;
        var state = StorageCleanupState.Completed;
        var before = VolumeStillMounted() ? WindowsStorage.ReadFreeSpace(drive) : null;
        foreach (var item in Items)
        {
            if (cancellation.IsCancellationRequested)
            {
                state = StorageCleanupState.Cancelled;
                break;
            }
            if (!VolumeStillMounted())
            {
                state = StorageCleanupState.VolumeChanged;
                break;
            }

            var result = ApplyItem(item, cancellation);
            switch (result.Outcome)
            {
                case StorageRemovalOutcome.Deleted: deleted++; break;
                case StorageRemovalOutcome.Skipped: skipped++; break;
                case StorageRemovalOutcome.Failed: failed++; break;
            }
            onItem?.Invoke(result);
        }
        var stillMounted = VolumeStillMounted();
        if (!stillMounted && state == StorageCleanupState.Completed)
            state = StorageCleanupState.VolumeChanged;
        var after = stillMounted ? WindowsStorage.ReadFreeSpace(drive) : null;
        return new(state, deleted, skipped, failed, Items.Count - deleted - skipped - failed, before, after);
    }

    private StorageRemovalResult ApplyItem(StorageCandidate item, CancellationToken cancellation)
    {
        if (!item.CanDelete || !scan.MayRemove(item.Path) || item.Snapshot is not { } approved)
            return new(item.Path, StorageRemovalOutcome.Skipped, "Item identity is unavailable or outside the approved scope.");

        try
        {
            var parents = new Stack<string>();
            for (var path = Path.GetDirectoryName(item.Path)!; !StringComparer.OrdinalIgnoreCase.Equals(path, drive);
                 path = Path.GetDirectoryName(path)!)
                parents.Push(path);

            foreach (var parent in parents)
            {
                var flags = File.GetAttributes(scan.OnVolume(parent));
                if ((flags & (FileAttributes.Directory | StorageScan.ExcludedAttributes)) != FileAttributes.Directory)
                    return new(item.Path, StorageRemovalOutcome.Skipped, $"Ancestor could not be verified: {parent}");
            }

            var nativeParent = scan.OnVolume(Path.GetDirectoryName(item.Path)!);
            using var parentHandle = WindowsStorage.OpenItem(nativeParent, 0, FileShare.ReadWrite);
            if (!WindowsStorage.MatchesPath(parentHandle, nativeParent) ||
                WindowsStorage.ReadSnapshot(parentHandle, StorageScan.ExcludedAttributes) is not { IsDirectory: true })
                return new(item.Path, StorageRemovalOutcome.Skipped, "The parent directory could not be verified.");

            var nativePath = scan.OnVolume(item.Path);
            using var handle = WindowsStorage.OpenItem(nativePath, WindowsStorage.DeleteAccess,
                item.IsEmptyFolder ? FileShare.Read : FileShare.None);
            if (handle.IsInvalid && WindowsStorage.IsSharingConflict(Marshal.GetLastPInvokeError()))
                return new(item.Path, StorageRemovalOutcome.Skipped, "Windows reports that the item is open or locked.");
            if (!MatchesReview(handle, nativePath, approved, item.IsEmptyFolder))
                return new(item.Path, StorageRemovalOutcome.Skipped, "The item changed, is in use, or could not be revalidated.");

            if (item.IsEmptyFolder && Directory.EnumerateFileSystemEntries(nativePath).Any())
                return new(item.Path, StorageRemovalOutcome.Skipped, "The folder is no longer empty.");
            if (cancellation.IsCancellationRequested || !VolumeStillMounted())
                return new(item.Path, StorageRemovalOutcome.Skipped, "Cleanup was cancelled or the volume was disconnected.");

            // The kernel rejects a nonempty directory and applies the disposition to this verified handle only.
            WindowsStorage.DeleteByHandle(handle);
            handle.Dispose();
            return IsMissing(nativePath)
                ? new(item.Path, StorageRemovalOutcome.Deleted, null)
                : new(item.Path, StorageRemovalOutcome.Failed, "Windows accepted removal, but the path could not be verified as absent.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new(item.Path, StorageRemovalOutcome.Failed, error.InnerException?.Message ?? error.Message);
        }
    }

    private bool MatchesReview(SafeFileHandle handle, string path, StorageItemSnapshot expected, bool directory) =>
        WindowsStorage.MatchesPath(handle, path) &&
        WindowsStorage.ReadSnapshot(handle, StorageScan.ExcludedAttributes) is { } current &&
        current.IsDirectory == directory && expected.Matches(current) &&
        (directory || !current.HasActivityAfter(scan.CutoffUtc));

    private static bool IsMissing(string path)
    {
        try { File.GetAttributes(path); return false; }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return true; }
    }

    private bool VolumeStillMounted()
    {
        try { return StringComparer.OrdinalIgnoreCase.Equals(VolumeId, WindowsStorage.GetVolumeId(drive)); }
        catch (IOException) { return false; }
    }

    private StorageCleanupReport EmptyReport(StorageCleanupState state) => new(state, 0, 0, 0, Items.Count, null, null);
}
