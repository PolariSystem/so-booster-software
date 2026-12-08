# daBeasto verification guide

Use this guide against the acceptance criteria of the version under review. Report the build or commit, Windows version, hardware relevant to the test, steps, expected and actual results, and any tests that could not be run. Attach a concise summary and keep raw traces or machine-specific data out of the public repository.

## Performance baseline

1. Use a Release build on the same Windows 11 PC for each comparison. Record the Windows build, hardware, power settings, and input data. Write down the steps for one repeatable work task and one repeatable game scene.
2. In Sprint 0, record both workloads in their usual configuration. Measure the diagnostic separately at startup, visible idle, and minimized idle. Capture time to a usable window, private committed memory and working set, CPU time, and disk activity. Later versions add measurements for an active profile. [Windows Performance Toolkit](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/), [process memory counters](https://learn.microsoft.com/en-us/windows/win32/api/psapi/ns-psapi-process_memory_counters_ex)
3. Once profiles are available, alternate runs with and without the applicable profile. Keep the work environment and game scene consistent and verify that supporting applications remain usable. Compare work task completion time and game frame-time distribution against variation across runs. [PresentMon](https://github.com/GameTechDev/PresentMon)
4. Set numerical targets using the first baseline. If a later build misses them, identify the component responsible from the trace. Compare alternative technology using the same view, data, and lifecycle.

## Feature and recovery checks

| Area | Cases to cover |
| --- | --- |
| Desktop shell | Check all seven routes, the six upcoming views, and retained Storage Cleanup state when navigating. Verify that the confirmation covers and blocks the sidebar. Exercise the 1100 × 680 minimum and a maximized layout. [M1-11](milestone-1-backlog.md#m1-11--navigate-the-desktop-product) |
| Storage cleanup | Use disposable local and USB fixtures. Hold one stale file open with delete sharing. Verify that Standard mode omits it, Deep scan reports it as in use, and cleanup skips a file opened after the scan. Verify age filtering, exclusions, totals, and a single confirmation. Check confirmation invalidation, a replaced file, a newly populated folder, and a reassigned drive letter. [Storage acceptance criteria](storage-cleanup.md) |
| Diagnostics | Processes that exit between samples, unavailable information, and minimized overhead. |
| Work Mode | The planned applications and their supporting processes stay usable. Preview, apply, and restore agree after a normal session, a partial failure, or an interrupted session. |
| Game Mode | Launch through the title's normal client and verify network play, audio, and peripherals with the profile active. End the session without affecting an unrelated process. |
| Local library | Import from a selected folder, confirm the executable or launcher, and handle a moved or missing file. |
| App maintenance | Insufficient usage history, reminder thresholds and permitted times, declined removal, ambiguous identity, and canceled or failed uninstall. Confirm removal before updating the library. |
| Catalog and downloads | Source availability, expired links, canceled transfers, and pause or resume on supported sources. |
| Dev Mode | Danger Zone disabled by default, per-action confirmation, denied Windows access, and restoration of temporary changes. Use a dedicated test environment for actions that can interrupt Windows. |
| Bootable USB recovery | Boot independently in a Windows 11 virtual machine and on supported physical hardware. Verify the correct Windows installation, locked BitLocker volumes, interrupted and repeated restore, and normal startup after a rollback. |
| Profile firewall | Test a new application with an undecided, allowed, blocked, and remembered choice. Check multiple instances, helpers shared with another active application, and apps already transferring data when the profile starts. Verify IPv4 and IPv6 connectivity, required LAN or VPN access, profile exit, and filter cleanup after an unexpected exit. |
| Traffic prioritization | Compare latency, jitter, and throughput with a competing transfer on the same PC. Run a separate test with a competing transfer from another device to establish what the local policy can influence. |

For expected behavior and Windows constraints, see the [technical plan](technical-plan.md).
