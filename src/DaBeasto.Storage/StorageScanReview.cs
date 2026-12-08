using System;
using System.Collections.Generic;
using System.Linq;

namespace DaBeasto.Storage;

public sealed class StorageScanReview
{
    private readonly StorageScan scan;

    internal StorageScanReview(StorageScan scan, IReadOnlyList<StorageCandidate> candidates, long skippedPaths)
    {
        this.scan = scan;
        Candidates = candidates;
        SkippedPaths = skippedPaths;
    }

    public string Root => scan.Root;
    public IReadOnlyList<StorageCandidate> Candidates { get; }
    public long SkippedPaths { get; }

    public StorageCleanupPlan PrepareCleanup(IEnumerable<string> selectedPaths)
    {
        var paths = new HashSet<string>(selectedPaths, StringComparer.Ordinal);
        var selected = Candidates.Where(item => item.CanDelete && paths.Remove(item.Path)).ToArray();
        if (paths.Count != 0)
            throw new ArgumentException("The cleanup selection contains a path that is ineligible or outside this completed scan.", nameof(selectedPaths));
        return new StorageCleanupPlan(scan, selected);
    }
}
