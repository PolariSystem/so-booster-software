# P0 storage cleanup

Storage cleanup is the first engineering priority in Milestone 1. It lets a user reclaim space selectively on a Windows 11 PC or a mounted USB storage device. The user keeps the volume, file system, and anything outside the confirmed selection. Work Mode and Game Mode can invoke the feature independently of their session settings.

## ST-01 | Choose the scan scope

**Story.** As a user, I want to choose a local drive, a mounted USB drive, or a folder on either so I can inspect the storage I intend to clean.

- Each scan has one selected volume or folder. Identify the volume beyond its drive letter so reconnecting or replacing a USB device cannot redirect the operation.
- Start in Standard mode. Let the user opt in to **Deep scan**. Switching modes clears the current scan results and any pending confirmation.
- Start only on request. List local fixed and removable volumes. A USB drive can appear as either type. Leave unavailable or disconnected volumes out of the scan and report the reason if a selected volume becomes unavailable. Drive letter reuse invalidates the preview. [Windows volume information](https://learn.microsoft.com/en-us/windows/win32/fileio/obtaining-volume-information)
- Let the user add or remove folder exceptions. Skip each excluded subtree before opening its directory for enumeration. Omit excluded items from the candidates, automatic selection, and totals. Save folder exceptions with the volume identity and relative path for future scans when settings are available. A change to the exceptions invalidates an older cleanup preview.
- Exclude protected Windows and application data, hidden and offline items, and reparse points such as symbolic links, junctions, and mounted folders. Report skipped and inaccessible paths. An inaccessible folder is never classified as empty.

## ST-02 | Review automatic selections and their size

**Story.** As a user, I want to see the files and empty folders that daBeasto suggests, their selection counts, and how much space the selection could reclaim.

- Start with a configurable age threshold of 180 days. Require an older recorded modification date and no more recent creation, modification or access date. Show the dates available and the reason for the suggestion. An old access timestamp is a hint because file systems can disable, delay or round access-time updates. A recent timestamp excludes the item. [Windows file times](https://learn.microsoft.com/en-us/windows/win32/sysinfo/file-times)
- Suggest a folder only when enumeration completes successfully and finds zero entries. A parent containing an excluded, hidden, or inaccessible child is still nonempty. The selected scan root is never a cleanup candidate.
- Show candidate paths and their inclusion checkboxes in the **Candidates** table. The table is the review surface for cleanup. Preselect old-file suggestions with a usable space estimate and truly empty folders. File suggestions with an unknown estimate remain available for manual review. The user can clear the selection and change individual checkboxes before cleanup.
- Use Windows sharing and deletion-access checks on files that meet the age and scope rules. Standard mode omits files that Windows reports open or locked, and files whose access cannot be verified. Deep scan includes those files with a red **In use** or **Unverified** status and highlights eligible rows in green. Risk rows are informational in the current milestone and contribute zero to the cleanup selection and totals. Static application dependencies require separate detection. [Windows file-sharing checks](https://learn.microsoft.com/en-us/windows/win32/fileio/creating-and-opening-files)
- Show the number of selected files and selected empty folders separately. Recalculate both counts and the estimated bytes for the selected volume whenever the selection changes. Display logical file size separately from the estimated reclaimable bytes. Use Windows-reported allocation where available and report how many selected files have an unknown estimate. Avoid attributing space multiple times to files with multiple hard links. Empty folders contribute zero to the space estimate. [Windows allocation information](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_standard_info)
- Keep scanning and preview read-only. Stream results and let the caller cancel. A cancellation or invalidated volume binding leaves the partial result unavailable for cleanup. Use synthetic or disposable drives for compatibility and performance checks.

## ST-03 | Confirm and apply a reviewed cleanup

**Story.** As a user, I want to confirm permanent deletion once from the candidate list so I can clean up the items I already reviewed.

- In the desktop app, **Delete selected** opens one centered alert above a dimmed, inactive workspace. The alert shows the scope, selected file and folder counts, estimated space, and the permanent consequence. Keyboard focus starts on **Cancel** and stays within the alert. **Delete permanently** starts cleanup immediately. **Cancel** or **Esc** dismisses the alert and preserves the selection and its files.
- A pending confirmation applies to its original selection and scan scope. Any change invalidates it. A change to the scope, age threshold, or exclusions requires a new scan.
- In the interactive CLI, show the exact paths and totals and request a single keypress to confirm permanent deletion.
- Use permanent deletion on both local and USB volumes. Revalidate the reviewed items before acting and skip replacements, changed or excluded items, and folders that now contain entries. Require exclusive access immediately before removing a file, so a file opened after the scan is skipped. Remove empty folders with a nonrecursive operation. [Windows handle-based removal](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-setfileinformationbyhandle)
- Keep cleanup within the selected volume and reviewed items. Stop on cancellation or device removal, preserve per-item results already recorded, and require a new review before retrying. Report deletions, skipped entries, failures, and unprocessed items separately. Show the observed change in volume free space separately from the pre-cleanup estimate.
- Run with the current user's permissions. Before shipping, QA verifies the fresh identity check, the single confirmation, and interruption behavior on disposable USB media. Formatting, partition changes, and unattended cleanup are outside this feature.

## ST-04 | Select risk items in Dev Mode

**Story.** As an advanced user, I want to select specific risk items from Deep scan after explicitly enabling the permission in **Settings > Danger Zone** so I can decide whether to request cleanup for them.

- Schedule this story for Milestone 4, Sprint 7. The permission is off by default and applies only while Dev Mode is active.
- With the permission enabled, the user may select individual red rows. Keep the risk label and reason visible. Leave red rows unchecked by default and identify their risk in the single cleanup confirmation.
- Turning off the permission or leaving Dev Mode clears the red selections and any pending confirmation. Windows access rights and active file locks still determine whether the operation can complete. Report denied or locked items in the cleanup result.

## Delivery order

| Increment | Outcome |
| --- | --- |
| P0 scan foundation | Windows volume discovery, folder exceptions, read-only scan, automatic candidate selection, and selection totals. Run the headless tool with disposable fixtures. |
| P0 cleanup execution | Review and confirm selections in the CLI or the low-fidelity desktop prototype, revalidate item identities, and permanently remove approved items. Complete physical USB verification on a test PC. Save exceptions when desktop settings are available. |
| Milestone 4 · Sprint 7 | Add the opt-in Dev Mode permission for manually selecting Deep scan risk items. |

## Open the desktop prototype

From the repository root in PowerShell 7.6 on Windows, launch with a fresh synthetic folder and its test exclusion already selected.

```powershell
pwsh -NoProfile -Sta -File tests/storage-cleanup/Start-StorageDesktop.ps1 -TestFixture
```

Select **Scan storage** and review the paths and selection totals in **Candidates**. Choose **Delete selected**, then **Delete permanently** in the alert. The **Cleanup results** tab shows the outcome for each processed item. The prototype uses Windows controls and follows the Sprint 0 interaction sequence for storage inspection, preview, execution, and closure. [Sprint 0 Figma flow](https://www.figma.com/proto/Px64D5q9tGWBvBB76gFiqj/daBeasto-Project?page-id=13%3A2&node-id=14-103&scaling=contain)

Enable **Deep scan** and scan again to inspect risk items alongside eligible candidates. Green rows are eligible for selection. Red rows show **In use** or **Unverified** and are excluded from cleanup.

For an SDK build, use `dotnet run --project src/DaBeasto.Storage.Desktop`. See the [desktop and cleanup test case](../tests/storage-cleanup/test-case.md) for verification steps.

## Run the scan foundation

Use the .NET 10 SDK on Windows. The headless tool writes one JSON object per line. It lists volumes and scans an explicitly selected scope. Results can contain private paths, so keep them local.

```powershell
dotnet run --project src/DaBeasto.Storage.Tool -- volumes
dotnet run --project src/DaBeasto.Storage.Tool -- scan 'E:\' --days 180 --exclude 'E:\Projects' --exclude 'E:\Backups'
```

Use the final `summary` record for the automatic selection counts and the known estimated bytes. A scan without that record is incomplete. The library also aggregates the totals for an edited selection.

Pass `--deep` to include risk records. These have `canDelete: false` and contribute to the `riskItems` summary count.

Use the [synthetic fixture and test case](../tests/storage-cleanup/test-case.md) to verify this workflow before scanning personal files.

## Review and apply a cleanup

Use `clean` in an interactive console. It rescans the source, lists the exact paths to be deleted, and displays the selection totals. Use repeatable `--only` arguments to select specific candidates, `--keep` to leave specific candidates in place, and `--exclude` to skip an entire folder. These options accept absolute paths. Press **Y** once to confirm or any other key to cancel.

This example selects just the empty folder from a fresh synthetic fixture.

```powershell
$fixture = ./tests/storage-cleanup/New-Fixture.ps1
dotnet run --project src/DaBeasto.Storage.Tool -- clean $fixture --only (Join-Path $fixture 'empty')
```

Use the final `cleanupSummary` for the counts and the observed free-space change.
