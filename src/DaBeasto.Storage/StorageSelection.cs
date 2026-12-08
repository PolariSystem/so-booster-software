using System;
using System.Collections.Generic;

namespace DaBeasto.Storage;

public enum StorageCandidateStatus { Eligible, InUse, Unverified }

public sealed record StorageCandidate(
    string Path,
    string Reason,
    bool IsEmptyFolder,
    long LogicalBytes,
    long? EstimatedReclaimableBytes,
    DateTimeOffset? CreatedUtc,
    DateTimeOffset? ModifiedUtc,
    DateTimeOffset? AccessedUtc,
    bool Preselected)
{
    public StorageCandidateStatus Status { get; init; }
    public bool CanDelete => Status == StorageCandidateStatus.Eligible;
    internal StorageItemSnapshot? Snapshot { get; init; }
}

public abstract record StorageFinding
{
    public sealed record Candidate(StorageCandidate Item) : StorageFinding;
    public sealed record Skipped(string Path, string Reason) : StorageFinding;
}

public readonly record struct StorageSelection(
    long SelectedFiles,
    long SelectedEmptyFolders,
    long LogicalBytes,
    long KnownEstimatedReclaimableBytes,
    long FilesWithUnknownEstimate)
{
    public StorageSelection Include(StorageCandidate candidate)
    {
        if (candidate.IsEmptyFolder)
            return this with { SelectedEmptyFolders = SelectedEmptyFolders + 1 };

        return new(
            SelectedFiles + 1,
            SelectedEmptyFolders,
            LogicalBytes + candidate.LogicalBytes,
            KnownEstimatedReclaimableBytes + candidate.EstimatedReclaimableBytes.GetValueOrDefault(),
            FilesWithUnknownEstimate + (candidate.EstimatedReclaimableBytes.HasValue ? 0 : 1));
    }

    public static StorageSelection Summarize(IEnumerable<StorageCandidate> selected)
    {
        var totals = new StorageSelection();
        foreach (var candidate in selected)
            totals = totals.Include(candidate);
        return totals;
    }
}
