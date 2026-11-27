# daBeasto roadmap

The first release targets Windows 11 x64. Versions below are planned internal increments. The [contribution guide](../CONTRIBUTING.md) describes sprint roles and review, and the [technical plan](technical-plan.md) describes how the features fit together.

## Milestones and sprint versions

| Milestone | Sprint and version | Deliverable |
| --- | --- | --- |
| **1. Session optimizer** | 0 · `0.0.1` | Read-only diagnostics, a repeatable performance baseline, and the Figma flow for diagnostics, profile preview, and active session. |
| | 1 · `0.1.0` | Work Mode profiles for full work environments, with preview, activation, and restoration of session settings. |
| | 2 · `0.2.0` | Game Mode profiles configured per game. Verify connectivity, audio, peripherals, and recovery after an interrupted session. |
| **2. Local library and app maintenance** | 3 · `0.3.0` | Import games and work applications from selected folders, launch them with a profile, and identify installed apps for maintenance. |
| | 4 · `0.4.0` | Track observed use, notify at configurable inactivity thresholds and times, and let the user confirm and start an uninstall from daBeasto. |
| **3. Online catalog and downloads** | 5 · `0.5.0` | Search verified sources for games and work apps and open official purchase or download links. |
| | 6 · `0.6.0` | Add a download queue for supported sources, with pause and resume where available, and a browser extension that can hand off eligible links. |
| **4. Advanced process controls and recovery** | 7 · `0.7.0` | Add Dev Mode and its Danger Zone setting. Verify manual actions on running processes, including critical targets where Windows permits the action, and restore temporary priority changes. |
| | 8 · `0.8.0` | Deliver bootable USB recovery for persistent settings changed by daBeasto. Evaluate system-wide launch restrictions for eligible third-party apps and verify rollback from the USB. |
| **5. Profile firewall and traffic prioritization** | 9 · `0.9.0` | Add an optional per-application firewall for Work Mode and Game Mode. Deliver permission prompts, remembered decisions, automatic removal of session access on app exit, and filter cleanup when the profile ends. |
| | 10 · `0.10.0` | Measure latency and throughput under competing traffic. Evaluate outbound limits and prioritization on supported Windows configurations. |

## Sprint 0 acceptance criteria

| Work item | Acceptance criteria |
| --- | --- |
| **Read-only diagnostic** | Open the Windows 11 x64 diagnostic and identify running applications and their observed CPU and memory use. Missing access and processes that exit between samples are handled without failing the view. The diagnostic performs read-only inspection. |
| **Performance baseline** | Record the machine and settings, the workload steps, and the measurement results so QA can repeat one work task and one game scene. Measure the diagnostic's own overhead separately. [Verification guide](verification.md#performance-baseline) |
| **Figma prototype** | Demonstrate the flow from diagnostics to profile preview and a simulated active session. The product owner can identify what would change, which dependencies the profile preserves, and how to end the session. |

Work Mode and Game Mode build on the diagnostic and the initial measurement. Later sprints use the baseline to evaluate changes to session behavior and resource usage.

### Design direction for the prototype

Use a graphite background and warm white text, with red for the primary action and orange for changes that need attention. Use thin angular dividers to separate functional areas. Build the interface with original geometry and typography. Future themes can change the palette while sharing the same controls and states.

Prototype the profile preview opening outward from the center in about 200 ms, a high-contrast hover treatment around 100 ms, and one brief pulse on activation. Show a distinct keyboard focus state and a static equivalent when Windows animations are disabled. Keep text and resize cursors native. Use the project Figma file shared by the product owner.

## Repositories

`PolariSystem/so-booster-software` is the application repository for code, documentation, and Windows releases. `dabeasto-site` is the proposed separate repository for the future landing page, which can present Work Mode and Game Mode and link to official releases. [Application repository](https://github.com/PolariSystem/so-booster-software), [GitHub Pages](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages)
