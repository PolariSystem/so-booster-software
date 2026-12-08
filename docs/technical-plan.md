# daBeasto technical plan

## Product scope

The first release targets Windows 11 x64. This plan describes the expected behavior and Windows integration. See the [roadmap](roadmap.md) for delivery order and the [verification guide](verification.md) for test procedures.

Each Work Mode profile represents a work environment. It defines which applications and supporting processes to keep available, such as an editor or IDE, a browser, a communication app, and file sync when the workflow requires them. The profile reduces resource contention from selected background processes during the session.

Game Mode preserves the dependencies of a title launched through its normal executable or client. Connectivity contributions can add launcher recognition and compatibility profiles for documented launch flows. [Steamworks authentication and ownership](https://partner.steamgames.com/doc/features/auth)

## Architecture

See the [software architecture](architecture.md) for the project dependency map, module boundaries, and desktop composition.

| Component | Responsibility |
| --- | --- |
| Desktop interface | Present diagnostics, profile previews, session state, and manual actions. |
| Session logic | Determine which actions a profile applies and record the original settings for restoration. Keep this logic independent of the UI. |
| Windows integration | Observe processes, check access, and apply supported actions. Surface Windows errors to the user. |
| Storage cleanup | Discover Windows volumes, inspect the selected scope, enforce folder exceptions, and summarize selection. Keep file mutation behind a separately confirmed operation. |
| Profile firewall | Apply temporary connection rules for the active profile and track approved application lifetimes. |
| Recovery utility | Read and validate recovery records and restore matching persistent settings outside the installed Windows system. |

## Feature behavior

### Selective storage cleanup

The `DaBeasto.Storage` library binds scans to a Windows volume identifier, honors folder exceptions, and produces candidate counts and allocation estimates. The CLI and the low-fidelity WPF desktop prototype use this library. Standard scans exclude files with sharing conflicts or unverifiable access. Deep scans include them as informational risk rows. Cleanup rechecks the mounted volume and item metadata, then permanently removes approved files and empty directories through verified Windows handles. See the [P0 requirements and commands](storage-cleanup.md).

### Local library and online catalog

The local library imports applications and games from user-selected folders. The user confirms the executable or launcher and can associate a profile. The online catalog records where each listing came from and uses verified sources for metadata and official purchase or download links. A browser extension can hand off eligible links to the download queue when that feature ships.

### App maintenance

- Track the last observed interactive use of installed apps locally after the user opts in. Show usage as unknown when there is insufficient history to cover the selected inactivity threshold. Exclude system components and shared runtimes from uninstall suggestions.
- Let the user configure the inactivity threshold and the time window for reminders. The notification names the app and its last observed use and lets the user review the app, defer the reminder, or dismiss it.
- Start removal only after the user confirms the exact installed app. Use a supported uninstaller, such as WinGet for an unambiguous match, and open Windows Installed Apps when direct removal is unavailable. Verify the result before marking the app as removed. [WinGet uninstall](https://learn.microsoft.com/en-us/windows/package-manager/winget/uninstall)

### Dev Mode and Danger Zone

- Milestone 4 adds a separate Danger Zone permission for selecting Deep scan risk items while Dev Mode is active. The feature keeps each reason visible and does not change the access rights or sharing rules enforced by Windows. [ST-04](storage-cleanup.md#st-04--select-risk-items-in-dev-mode)

- **Settings > Danger Zone** unlocks advanced manual actions and is off by default. Dev Mode shows the target, the requested change, and its consequences. For a critical process, the user must confirm the specific action after seeing that stopping it can cause Windows to crash and cause loss of unsaved work. Work Mode and Game Mode use the standard profile actions. [Identifying critical processes](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-isprocesscritical), [critical process termination](https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/bug-check-0xef--critical-process-died)
- Dev Mode offers temporary priority reductions, a normal close where available, and an explicitly confirmed stop when Windows grants the necessary access. This applies to critical processes where Windows permits the specific action. The application reports denied operations. Restore temporary priority changes using the session recovery record. [Process priority](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-setpriorityclass), [normal close](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.closemainwindow?view=net-10.0), [process access rights](https://learn.microsoft.com/en-us/windows/win32/procthread/process-security-and-access-rights)
- Preventing a future launch is a separate action. Evaluate Windows-supported application control for eligible third-party executables, with scope and rollback checks, before offering a system-wide block. Make persistent changes that can affect startup available after verifying offline rollback for those changes. [AppLocker overview](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/app-control-for-business/applocker/what-is-applocker)

### Bootable USB recovery

- Before applying a persistent change that can affect startup, save the original and intended settings in a versioned recovery record tied to the Windows installation. Provide an export to the recovery USB so the record can be accessed independently of the installed operating system.
- Run a standalone, lightweight recovery utility from a Windows PE USB even when the installed Windows system fails to boot. Use Microsoft's ADK and WinPE add-on to prepare the boot media. Identify the Windows installation, preview the recorded changes, and revert only matching settings written by daBeasto. Windows starts its processes and services from the restored configuration on the next boot. [Windows PE](https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/winpe-intro?view=windows-11), [bootable Windows PE media](https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/winpe-create-usb-bootable-drive?view=windows-11)
- If the volume is locked by BitLocker, prompt the user to unlock it with their recovery credential before restoring settings. Keep recovery credentials out of daBeasto records. [BitLocker recovery](https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/recovery-overview)
- Verify independent USB startup and normal Windows startup after rollback. Follow the [recovery test cases](verification.md#feature-and-recovery-checks).

### Profile firewall

The firewall is optional for each profile. It blocks outbound internet access for applications outside the approved set while the profile is active. In Work Mode the set consists of approved work applications and the tools they depend on. In Game Mode it includes the game, its launcher, and other approved dependencies. Both modes preserve the Windows networking services and local network or VPN access required for the session. Preview which applications will keep access before activating the filter.

| Event | Expected behavior while the profile is active |
| --- | --- |
| An approved application runs | Grant outbound access for the active application and the supporting processes included in its profile. |
| A newly opened application requests access | Show its identity with **Allow**, **Block**, and **Remember for this profile**. Block outbound attempts until the user decides. An application may need to retry after approval. |
| The last tracked instance of an approved application exits | Revoke its temporary access. Its helpers lose the grant unless another active application or the profile still requires them. |
| An application with a remembered decision reopens | Apply the saved decision without prompting again. The user can change or clear it in the profile. |
| The profile ends or daBeasto's filtering session closes | Remove the temporary rules and return to the existing Windows network policy. If activation fails, remove any partial rules and report the failure. |

Use simplewall as a behavior reference. Evaluate a Windows Filtering Platform (WFP) implementation with application identity and dynamic filters that Windows removes when the filtering session ends. Keep existing Windows Firewall and organization policies in effect. Verify rule changes against connections already open when a profile starts or a grant is revoked. [simplewall](https://github.com/henrypp/simplewall), [WFP application filtering](https://learn.microsoft.com/en-us/windows/win32/fwp/application-layer-enforcement--ale-), [dynamic filter sessions](https://learn.microsoft.com/en-us/windows/win32/api/fwpmtypes/ns-fwpmtypes-fwpm_session0), [connection reauthorization](https://learn.microsoft.com/en-us/windows/win32/fwp/ale-re-authorization)

The firewall reduces competition from other applications on the same PC by controlling access. Evaluate outbound throttling and priority marking separately on supported Windows configurations. A priority mark depends on downstream equipment honoring it. Link capacity, traffic from other devices, and conditions upstream of the PC all affect the bandwidth available to the game or work session. [Windows QoS policy controls](https://learn.microsoft.com/en-us/windows-server/networking/technologies/qos/qos-policy-manage)

## Stack recommendation

Start with **C# and .NET 10 LTS, with WPF for the interface**. WPF provides templates, animation, and controls for profiling and the approved daBeasto design direction. Keep session logic in a C# library independent of WPF and put Windows API calls behind a small platform layer. This allows a second UI to use the same data and session behavior in a comparison. [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/), [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [native interoperability](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/best-practices)

| Alternative | When to consider it |
| --- | --- |
| **WinUI 3 with C#** | Microsoft recommends it for new Windows desktop apps in general. Benchmark it first if WPF misses startup or memory targets. Native AOT is available in supported configurations, and the Windows App SDK has its own deployment requirements. [Windows App SDK](https://learn.microsoft.com/en-us/windows/apps/whats-new/coming-to-windows), [Native AOT](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/release-notes/windows-app-sdk-1-6#native-aot-support), [deployment](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/deploy-overview) |
| **WinForms with C#** | A candidate for a utility built mostly around standard tables and controls. The proposed interface and motion would require more custom work. [WinForms](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/overview/) |
| **Rust or C++ with Win32** | Consider a native component if profiling identifies a meaningful bottleneck in the Windows integration. Building the whole UI on Win32 would require more desktop functionality to be built or integrated. [Rust for Windows](https://learn.microsoft.com/en-us/windows/dev-environment/rust/rust-for-windows), [C++ with Win32](https://learn.microsoft.com/en-us/windows/win32/learnwin32/learn-to-program-for-windows) |
| **Tauri with Rust** | Consider it if sharing web UI becomes a requirement. Its Windows frontend uses WebView2, so measure the full process tree as well as the installer. [Tauri prerequisites](https://v2.tauri.app/start/prerequisites/) |

Measure download size and installed size separately from memory use. A framework-dependent WPF build uses the machine's .NET Desktop Runtime. A self-contained build includes that runtime. The .NET SDK disables assembly trimming for WPF. [Publishing in .NET](https://learn.microsoft.com/en-us/dotnet/core/deploying/), [WPF trimming compatibility](https://learn.microsoft.com/en-us/dotnet/core/deploying/trimming/incompatibilities#wpf)

## Runtime and recovery

- Sample processes at a measured interval while diagnostics are visible. Stop UI refreshes when minimized and use process-exit notifications to end a session when applicable.
- Virtualize long lists. Run the initial version as a single user process. Load the catalog and downloads on demand as those features ship. [WPF control performance](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/optimizing-performance-controls)
- Save original settings before applying changes and preserve the local recovery record until restoration completes. After an interrupted session, restore changes made by daBeasto only where the original process still exists and the setting still matches the value daBeasto applied. Use the PID and start time to detect PID reuse.
