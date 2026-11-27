# daBeasto technical plan

## Product scope

The first release targets Windows 11 x64. Sprint 0 covers read-only diagnostics, a performance baseline, and the Figma flow from diagnostics to profile preview and active session. Artista and Game follow, with the local library and a catalog of verified sources in later milestones.

Game profiles preserve the dependencies of a title launched through its normal executable or client. Connectivity contributions can add launcher recognition and compatibility profiles for documented launch flows. [Steamworks authentication and ownership](https://partner.steamgames.com/doc/features/auth)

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

## Sprint 0 benchmark

- Use Release builds on the same PC and record its Windows build, hardware, power settings, and test data. Measure time to a usable window, private committed memory and working set, CPU time, and disk activity during startup, visible idle, minimized idle, and an active profile. [Windows Performance Toolkit](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/), [process memory counters](https://learn.microsoft.com/en-us/windows/win32/api/psapi/ns-psapi-process_memory_counters_ex)
- Alternate several runs of the same video export and game scene with and without the profile. Compare export time and the distribution of frame times against run-to-run variation. [PresentMon](https://github.com/GameTechDev/PresentMon)
- Set quantitative targets after the first baseline. If a target is missed, use the trace to identify the component to optimize. Compare a second UI with the same view, data, and lifecycle before changing the stack.

## Contributing

| Area | First contribution |
| --- | --- |
| Diagnostics | Measure and group application usage during a real workload. Cover processes that exit between samples. |
| Profiles | Verify preview, apply, and restore behavior after partial application, unexpected exit, or a manual setting change. |
| Compatibility | Document dependencies on launchers, networking, audio, and peripherals for each application or game tested. |
| Library and catalog | Import applications from folders chosen by the user and integrate verified sources with permission to use the metadata and download files. |

Write project documentation in English. Describe the expected behavior and how to reproduce it when proposing a change. Include a measurement summary for changes that affect resource usage and remove machine-specific details from shared reports.

## Repository plan

`dabeasto` is the application repository for code, documentation, and future Windows releases. `dabeasto-site` is the proposed separate repository for the future landing page. A static landing page can present Artista and Game and link to the official releases. [GitHub Pages](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages)
