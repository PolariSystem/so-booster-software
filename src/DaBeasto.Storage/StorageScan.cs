using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace DaBeasto.Storage;

public enum StorageScanMode { Standard, Deep }

public sealed class StorageScan
{
    public const int DefaultMinimumAgeDays = 180;
    internal const FileAttributes ExcludedAttributes =
        FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint | FileAttributes.Offline;
    private static readonly EnumerationOptions Enumeration = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
        RecurseSubdirectories = false,
    };
    private static readonly string[] ProtectedRootNames =
    [
        "Windows", "Windows.old", "Program Files", "Program Files (x86)", "ProgramData", "$Recycle.Bin",
        "System Volume Information", "Recovery", "Boot", "EFI", "PerfLogs", "$WinREAgent",
        "pagefile.sys", "hiberfil.sys", "swapfile.sys",
    ];

    private readonly string volumeRoot;
    private readonly string[] excludedFolders;
    private readonly string[] protectedPaths;
    private readonly string profile;
    private readonly string? profilesParent;

    public StorageScan(
        string location,
        int minimumAgeDays = DefaultMinimumAgeDays,
        IEnumerable<string>? excludedFolders = null,
        TimeProvider? clock = null,
        StorageScanMode mode = StorageScanMode.Standard)
    {
        WindowsStorage.EnsureWindows();
        ArgumentOutOfRangeException.ThrowIfLessThan(minimumAgeDays, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minimumAgeDays, 36500);
        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode));
        Mode = mode;
        Root = NormalizeDrivePath(location);
        volumeRoot = Path.GetPathRoot(Root)!;
        VolumeId = WindowsStorage.GetVolumeId(volumeRoot);
        CutoffUtc = (clock ?? TimeProvider.System).GetUtcNow().AddDays(-minimumAgeDays);
        this.excludedFolders = (excludedFolders ?? []).Select(NormalizeDrivePath).ToArray();

        profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        profilesParent = profile.Length > 0 ? Path.GetDirectoryName(profile) : null;
        protectedPaths =
        [
            .. ProtectedRootNames.Select(name => Path.Combine(volumeRoot, name)),
            .. new[]
            {
                Environment.SpecialFolder.Windows, Environment.SpecialFolder.ProgramFiles,
                Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.CommonApplicationData,
                Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData,
            }.Select(folder => Environment.GetFolderPath(folder)).Where(path => path.Length > 0),
            .. (profile.Length > 0 ? new[] { Path.Combine(profile, "AppData") } : []),
        ];

        ValidateSelectedFolder();
    }

    public string Root { get; }
    public string VolumeId { get; }
    public DateTimeOffset CutoffUtc { get; }
    public StorageScanMode Mode { get; }

    public StorageScanReview CompleteReview(CancellationToken cancellation = default)
    {
        var candidates = new List<StorageCandidate>();
        long skippedPaths = 0;
        foreach (var finding in Enumerate(cancellation))
        {
            if (finding is StorageFinding.Candidate candidate)
                candidates.Add(candidate.Item);
            else
                skippedPaths++;
        }
        return new StorageScanReview(this, candidates.AsReadOnly(), skippedPaths);
    }

    public StorageCleanupPlan PrepareCleanup(Func<StorageCandidate, bool>? select = null, CancellationToken cancellation = default)
    {
        select ??= candidate => candidate.Preselected;
        var selected = Enumerate(cancellation).OfType<StorageFinding.Candidate>()
            .Select(finding => finding.Item).Where(item => item.CanDelete && select(item)).ToArray();
        return new StorageCleanupPlan(this, selected);
    }

    public IEnumerable<StorageFinding> Enumerate(CancellationToken cancellation = default)
    {
        var pending = new Stack<string>();
        pending.Push(Root);
        while (pending.TryPop(out var path))
        {
            cancellation.ThrowIfCancellationRequested();
            var (entries, openError) = TryOpenDirectory(path);
            if (entries is null)
            {
                yield return new StorageFinding.Skipped(path, openError!);
                continue;
            }

            using (entries)
            {
                var hasEntries = false;
                while (true)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var (entry, readError) = ReadNext(entries);
                    if (entry is null)
                    {
                        if (readError is not null)
                            yield return new StorageFinding.Skipped(path, readError);
                        else if (!hasEntries && path != Root)
                            yield return ReviewEmptyFolder(path);
                        break;
                    }

                    // Hidden entries and excluded subfolders still make their parent nonempty.
                    hasEntries = true;
                    var child = Path.Combine(path, entry.Name);
                    if (GetExclusionReason(child) is { } exclusion)
                    {
                        yield return new StorageFinding.Skipped(child, exclusion);
                        continue;
                    }

                    if ((entry.Attributes & ExcludedAttributes) != 0)
                    {
                        yield return new StorageFinding.Skipped(child, "Hidden, system, offline, or linked item");
                        continue;
                    }

                    if (entry is DirectoryInfo)
                        pending.Push(child);
                    else if (entry is FileInfo file && ReviewFile(child, file) is { } finding)
                        yield return finding;
                }
            }
        }

        // A reused drive letter must not produce a complete plan for the wrong volume.
        if (!StringComparer.OrdinalIgnoreCase.Equals(VolumeId, WindowsStorage.GetVolumeId(volumeRoot)))
            throw new IOException("The selected volume changed during the scan. Scan it again.");
    }

    private StorageFinding? ReviewFile(string path, FileInfo file)
    {
        try
        {
            var created = AsTimestamp(file.CreationTimeUtc);
            var modified = AsTimestamp(file.LastWriteTimeUtc);
            var accessed = AsTimestamp(file.LastAccessTimeUtc);
            if (modified is null)
                return new StorageFinding.Skipped(path, "Modification date unavailable");
            if (modified > CutoffUtc || created > CutoffUtc || (Mode == StorageScanMode.Standard && accessed > CutoffUtc))
                return null;

            var size = file.Length;
            var (snapshot, status) = WindowsStorage.InspectFileForCleanup(OnVolume(path), ExcludedAttributes);
            if (snapshot is not { } observed)
            {
                if (Mode != StorageScanMode.Deep)
                    return null;
                var reason = status == StorageCandidateStatus.InUse
                    ? "Windows reports that the file is open or locked."
                    : "Windows could not verify exclusive access and deletion permission.";
                return new StorageFinding.Candidate(new(path, reason, false, size, null, created, modified, accessed, false)
                {
                    Status = status,
                });
            }
            if (observed.IsDirectory || observed.Length != size || observed.LastWrite != modified.Value.ToFileTime())
                return new StorageFinding.Skipped(path, "File changed during the scan");
            if (accessed > CutoffUtc || observed.HasActivityAfter(CutoffUtc))
                return null;
            var estimate = observed.AllocatedBytes;
            return new StorageFinding.Candidate(new(
                path, "Old modification date with no newer recorded timestamp", false,
                size, estimate, created, modified, accessed, estimate.HasValue)
            {
                Snapshot = snapshot,
            });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new StorageFinding.Skipped(path, error.Message);
        }
    }

    private StorageFinding ReviewEmptyFolder(string path)
    {
        var snapshot = WindowsStorage.Inspect(OnVolume(path), ExcludedAttributes);
        if (snapshot is null || !snapshot.Value.IsDirectory)
            return new StorageFinding.Skipped(path, "Empty folder identity could not be verified");
        return new StorageFinding.Candidate(new(path, "Empty folder", true, 0, 0, null, null, null, true)
        {
            Snapshot = snapshot,
        });
    }

    private (IEnumerator<FileSystemInfo>? Entries, string? Error) TryOpenDirectory(string path)
    {
        try
        {
            var target = new DirectoryInfo(OnVolume(path));
            if (path != volumeRoot && (target.Attributes & ExcludedAttributes) != 0)
                return (null, "Folder became hidden, system, offline, or linked");
            return (target.EnumerateFileSystemInfos("*", Enumeration).GetEnumerator(), null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return (null, error.Message);
        }
    }

    private static (FileSystemInfo? Entry, string? Error) ReadNext(IEnumerator<FileSystemInfo> entries)
    {
        try
        {
            return entries.MoveNext() ? (entries.Current, null) : (null, null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return (null, error.Message);
        }
    }

    private void ValidateSelectedFolder()
    {
        var ancestors = new Stack<string>();
        for (var path = Root; !StringComparer.OrdinalIgnoreCase.Equals(path, volumeRoot); path = Path.GetDirectoryName(path)!)
            ancestors.Push(path);
        while (ancestors.TryPop(out var path))
        {
            if (GetExclusionReason(path) is { } reason)
                throw new ArgumentException($"The selected folder is out of scope ({reason}).");
            var attributes = File.GetAttributes(OnVolume(path));
            if ((attributes & FileAttributes.Directory) == 0 || (attributes & ExcludedAttributes) != 0)
                throw new ArgumentException("Select a folder outside hidden, system, offline, or linked paths.");
        }
        if (GetExclusionReason(Root) is { } rootReason)
            throw new ArgumentException($"The selected folder is out of scope ({rootReason}).");
    }

    private string? GetExclusionReason(string path)
    {
        if (excludedFolders.Any(folder => IsWithin(path, folder)))
            return "User exclusion";
        if (protectedPaths.Any(folder => IsWithin(path, folder)) ||
            (profilesParent is not null && IsWithin(path, profilesParent) &&
             !IsWithin(path, profile) && !IsWithin(profile, path)))
            return "Protected path";
        return null;
    }

    internal string OnVolume(string displayPath) => VolumeId + displayPath[volumeRoot.Length..];

    internal bool MayRemove(string path) => path != Root && IsWithin(path, Root) && GetExclusionReason(path) is null;

    private static DateTimeOffset? AsTimestamp(DateTime time) => time.Year > 1601 ? new DateTimeOffset(time) : null;

    public static string NormalizeDrivePath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (path.Length == 2 && path[1] == ':')
            path += Path.DirectorySeparatorChar;
        if (path.Length < 3 || !char.IsAsciiLetter(path[0]) || path[1] != ':' ||
            (path[2] != '\\' && path[2] != '/') || path.AsSpan(2).Contains(':'))
            throw new ArgumentException("Use a Windows drive letter or an absolute folder path.", nameof(path));
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    private static bool IsWithin(string path, string folder)
    {
        if (!path.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
            return false;
        return path.Length == folder.Length || Path.EndsInDirectorySeparator(folder) ||
            path[folder.Length] == Path.DirectorySeparatorChar;
    }
}
