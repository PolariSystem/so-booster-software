# daBeasto software architecture

daBeasto is a Windows 11 desktop application organized as a modular monolith. The WPF desktop process composes the features, while each feature owns its behavior and Windows integration. This gives users one workspace and lets contributors change a module without expanding the shell or depending on another module's views. Use the [product backlog](product-backlog.md) for scope and [desktop experience](desktop-experience.md) for navigation and interaction.

## Projects in this checkout

| Project | Responsibility |
| --- | --- |
| [DaBeasto.Storage.Desktop](../src/DaBeasto.Storage.Desktop/DaBeasto.Storage.Desktop.csproj) | Entry point for the desktop prototype. Owns window layout, navigation, upcoming views, and modal hosting. The storage workspace is its first functional view. |
| [DaBeasto.Storage](../src/DaBeasto.Storage/DaBeasto.Storage.csproj) | Storage use cases, scan and cleanup results, and the Windows file and volume adapter. |
| [DaBeasto.Storage.Tool](../src/DaBeasto.Storage.Tool/DaBeasto.Storage.Tool.csproj) | Console front end for the same storage use cases. |

```mermaid
flowchart LR
    Desktop["WPF shell and storage workspace"] --> Storage["Storage use cases"]
    CLI["Storage CLI"] --> Storage
    Storage --> Adapter["Windows storage adapter"]
```

Open the [root solution](../daBeasto.slnx) to see the buildable projects. Add a project when a delivered module needs its own dependency or build boundary. Keep the current storage project paths for the existing launch and verification commands. [Solution format](https://learn.microsoft.com/en-us/visualstudio/extensibility/internals/solution-dot-slnx-file?view=visualstudio)

## Desktop composition

- The shell owns stable destination IDs, navigation order, availability labels, content hosting, and the full-window modal surface. A **Coming soon** destination opens information about its purpose and planned capabilities. Opening or leaving it has no feature side effects.
- A feature workspace owns its views, selected items, and operation status. Keep a workspace instance alive when switching destinations so its ordinary UI state is available on return. Run system I/O off the WPF dispatcher and post results to the owning view. [WPF threading model](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/threading-model)
- Keep confirmation and execution separate. The shell can host and block the rest of the workspace, and the feature supplies the reviewed targets and decides whether an operation can run. In storage, a confirmed plan revalidates the volume, file identities, and eligibility just before making changes.
- Replace an upcoming destination's information view at its existing route when its first working use case passes review. Keep unrelated destinations, selections, and background operations isolated.

## Feature boundaries as they ship

| Feature | Owns | Collaborates through |
| --- | --- | --- |
| Storage Cleanup | Volume scope, folder exclusions, risk classification, selection, confirmed deletion, and outcomes. | Windows file and volume operations. |
| Sessions | Shared diagnostics, profile rules, preview, activation, session state, and restoration. Work Mode and Game Mode supply different profile inputs. | Windows process operations, requested launches from the library, and optional connection policy from Network. |
| App Library | Local entries, executable or launcher identities, observed use, maintenance reminders, and confirmed uninstall. | Windows inventory and uninstall routes. Pass a launch target and profile reference to Sessions. |
| Catalog & Downloads | Verified source adapters, listing attribution, download queue, and browser handoff. | Authorized source and transfer contracts. The browser extension only submits eligible requests. |
| Network | Per-profile application rules, prompts, remembered decisions, temporary filter lifetimes, and traffic measurements. | A session ID and approved application identities. Sessions requests policy and releases it when the session ends. |
| Advanced Tools and recovery | Dev Mode options, per-action review, recovery records, and the offline recovery utility. | Narrow operations offered by features and a versioned Windows installation recovery record. |

Keep native calls in the adapter owned by the feature. Add an interface at a boundary when it supports a real caller or a test double. Pass explicit identifiers and results between modules so they can evolve independently. Keep the bootable recovery utility independent of the desktop shell and the installed Windows application's runtime state.

## State, failures, and resource cost

- Use preview, apply, and outcome stages for actions that change the machine. Preserve per-target results on partial failure. A retry uses current identities and eligibility.
- Sessions owns one active profile at a time. Record original values before applying temporary changes. Persist and bind startup-affecting recovery records to the target installation before allowing a change requiring offline rollback.
- Store future preferences and records locally under feature ownership. Version persisted records and test a supported upgrade when the schema changes. Treat paths, device details, and activity records as private.
- Execute with the current user's permissions. Keep opt-in Dev Mode permissions at the action boundary. Recheck Windows permissions and target identity when executing.
- Start work on demand and keep future integrations inactive until enabled. Measure startup, idle, I/O, and active-session impact against the baseline when adding a background task or native integration.

## Feature delivery

Start at the [story and its acceptance criteria](product-backlog.md). Decide where the view, use case, and Windows operations belong. Define the normal, cancelled, denied, and interrupted outcomes that apply. Implement the smallest working path through the owning feature, validate it on synthetic data, and add physical Windows verification when relevant. The [contribution guide](../CONTRIBUTING.md) records the handoffs, and the [verification guide](verification.md) records the evidence.
