# ST-01 and ST-02 storage scan test case

**Objective.** Verify automatic candidates, subtree exceptions, counts, and the reclaimable space estimate in a disposable fixture.

Run the commands in PowerShell from the repository root. The automated verification uses PowerShell 7.6 or later with its .NET 10 runtime. The standalone CLI uses the .NET 10 SDK. Each fixture contains synthetic files and folders and is kept under `tests/storage-cleanup/fixtures`.

## Run the prepared case

```powershell
pwsh -NoProfile -File tests/storage-cleanup/Verify-StorageScan.ps1 -FixturePath tests/storage-cleanup/fixtures/sample
```

If `sample` is unavailable or its dates have aged, generate a fresh fixture and verify it. The generator leaves existing fixtures intact.

```powershell
$fixture = ./tests/storage-cleanup/New-Fixture.ps1
./tests/storage-cleanup/Verify-StorageScan.ps1 -FixturePath $fixture
```

## Inspect the preview manually

Use the prepared fixture, or keep the `$fixture` value returned by the generator. For the prepared fixture, set it with `$fixture = (Resolve-Path 'tests/storage-cleanup/fixtures/sample').Path`.

```powershell
$exclude = Join-Path $fixture 'keep'
dotnet run --project src/DaBeasto.Storage.Tool -- scan $fixture --days 180 --exclude $exclude
```

| Check | Expected result |
| --- | --- |
| Automatic file selection | `review/stale.bin` and `keep-extra/stale.bin` are preselected. |
| Empty directories | `empty` is selected. `hidden-child` has an entry and stays out of the selection. |
| Excluded subtree | `keep` produces one skipped entry. Nothing inside `keep` appears as a candidate. |
| Recent activity | `recent/opened.bin`, `recent/changed.bin` and `recent/copied.bin` stay out because an available timestamp is recent. |
| Selection summary | `selectedFiles` is 2, `selectedEmptyFolders` is 1, and `logicalBytes` is 16,384. On the prepared NTFS test volume, the estimate was also 16,384 bytes. Allocation can differ across file systems. |
| Selection edit and cancellation | The automated test removes one file from the selection and checks the new total of 8,192 logical bytes. It also checks that a cancelled scan cannot complete. |

Inspect the fixture after the scan. The files and folders should still be present.

## Desktop walkthrough

Run this command to open the prototype with a fresh synthetic folder and the `keep` exception already configured. PowerShell 7.6 requires the STA option for WPF.

```powershell
pwsh -NoProfile -Sta -File tests/storage-cleanup/Start-StorageDesktop.ps1 -TestFixture
```

1. Select **Scan storage**. Verify that the **Candidates** tab shows two selected files, one selected empty folder, and about 16 KiB on the local NTFS fixture.
2. Change one checkbox and confirm that the counts and size change. Select **Restore automatic selection** to reset the list. Choose **Delete selected** and verify that a centered alert dims the entire workspace and blocks clicks on the table. Use **Tab** and **Shift+Tab** to check focus stays in the alert. Press **Esc** and verify that the original selection remains available. Change the age or a folder exception and verify that a new scan is required.
3. Scan again. Clear the selection, check one synthetic file, and choose **Delete selected**. Verify that the alert shows the scope, one file, and the estimated space. Select **Cancel** and verify that the file and its checkbox remain.
4. Choose **Delete selected** again and click **Delete permanently** once. Verify that **Cleanup results** reports only the chosen file as deleted and the other fixture items remain.

Use `-VerifyLayout` in place of `-TestFixture` to automate the walkthrough, including deletion of one generated synthetic file, without opening a window.

### Standard and deep scan

Hold a generated `stale.bin` open for reading in a second process, using a handle that shares read, write, and delete. Standard mode omits that file. Enable **Deep scan** and scan again. Its row is red, labeled **In use**, and its checkbox is disabled in the current prototype. Eligible rows are green. Confirm that the excluded subtree stays out of both scans and the risk row contributes nothing to the selection totals. Close the handle before reusing the fixture.

## ST-03 confirmed cleanup test

Run the automated test from the repository root. It generates a new disposable fixture and applies cleanup there. The prepared `sample` remains available for the scan test.

```powershell
pwsh -NoProfile -File tests/storage-cleanup/Verify-StorageCleanup.ps1
```

| Check | Expected result |
| --- | --- |
| Decline the single confirmation or cancel | The selection remains in place and the summary reports unprocessed items. |
| Approve the single confirmation | Cleanup runs after one approval and reports only the reviewed items. |
| Open a selected file after scan | Cleanup skips it even if the other handle shares delete. |
| Replace an item after preview | The replacement stays in place even when its size and visible timestamps match. |
| Add a child after preview | The formerly empty directory and its new child stay in place. |
| Protected scope | The excluded folder and its files stay in place. |
| Confirm a folder that is still empty | Its directory is removed and recorded as deleted. |
| Permanent removal of an unchanged file | The item is recorded as deleted and its original path is absent. |

For physical USB verification, use a disposable USB with no files you need to keep. Replace `E:\` with the verified USB drive root before running these commands. The copy goes into a new, uniquely named folder.

```powershell
$fixture = ./tests/storage-cleanup/New-Fixture.ps1
$usbFixture = Join-Path 'E:\' ('dabeasto-' + [guid]::NewGuid().ToString('N'))
robocopy $fixture $usbFixture /E /COPY:DAT /DCOPY:DAT /R:0 /W:0
dotnet run --project src/DaBeasto.Storage.Tool -- scan $usbFixture --exclude (Join-Path $usbFixture 'keep')
dotnet run --project src/DaBeasto.Storage.Tool -- clean $usbFixture --only (Join-Path $usbFixture 'review/stale.bin')
```

Check the scan for `review/stale.bin` before using `clean`. Press **N** at the confirmation on the first run and verify that the file remains. On the second run, press **Y** once and verify that only the selected file is absent. Check the summary for the observed free-space change. Verify that removing the USB after preview stops the operation and that retrying requires a new review.
