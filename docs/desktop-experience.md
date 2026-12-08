# Desktop experience

daBeasto uses one Windows shell to bring storage cleanup, sessions, software, networking, and recovery into a predictable workspace. It opens on **Storage Cleanup**, the current functional module. The low-fidelity prototype uses standard WPF controls. Sprint ordering and delivery status come from the [product backlog](product-backlog.md) and [roadmap](roadmap.md).

The shell implements [M1-11](milestone-1-backlog.md#m1-11--navigate-the-desktop-product). Appearance themes are tracked as a shared desktop preference in [UX-01](product-backlog.md#ux-01--choose-an-appearance-theme).

## Window and navigation

```text
+-------------------------+---------------------------------------+
| daBeasto                | Destination title and status          |
|                         |                                       |
| Storage Cleanup         | Destination content                   |
| Work Mode               |                                       |
| Game Mode               | Storage: scan scope, candidates,      |
| App Library             | exceptions, selection, and results    |
| Catalog & Downloads     |                                       |
| Network                 | Coming soon: purpose and planned      |
| Advanced Tools          | capabilities                          |
+-------------------------+---------------------------------------+
```

- Keep the destination order and labels stable as capabilities ship. Selecting an upcoming destination opens its own information view so users can see where that feature will live.
- Each upcoming destination shows **Coming soon**, explains the work it will support, and lists the planned capabilities. Its product specification traces the work to sprints rather than release dates. When a capability ships, its working view takes the same place in navigation.
- Keep the active destination and keyboard focus distinguishable. Use standard tab order and text labels for status. Let the main workspace scroll within the shell. Fit the sidebar and usable workspace at 1100 × 680, and let the maximized workspace use the available space.
- Preserve a module's selection and in-progress work when the user visits another destination. The module owns its validation and cancellation. A confirmed destructive action uses a centered alert over a dimmed, inactive workspace and sidebar. **Cancel** receives initial focus and **Esc** dismisses the alert.

## Destination map

| Destination | Status in the current prototype | Planned sequence | Information and workflow |
| --- | --- | --- | --- |
| **Storage Cleanup** | Available | Sprint 0. Dev Mode risk selection in Sprint 7. | Choose a local or USB scope, configure folder exceptions, and run Standard or Deep scan. Review candidates, counts, and estimated space. Confirm permanent deletion and inspect outcomes. Deep scan uses text and color for risk. [Storage stories](storage-cleanup.md) |
| **Work Mode** | Coming soon | Diagnostics in Sprint 0. Work Mode in Sprint 1. | Measure running applications, then create a profile for a work environment. Preview proposed adjustments and protected dependencies, apply the profile, and restore the original settings when the session ends. [M1-01 and M1-04–07](milestone-1-backlog.md) |
| **Game Mode** | Coming soon | Shared diagnostics in Sprint 0. Game Mode in Sprint 2. | Configure a game and its normal launch route. Review adjustments and the launcher's, game's, and peripherals' dependencies. Show launch, active play, and restoration as separate states. [M1-08–10](milestone-1-backlog.md#sprint-2) |
| **App Library** | Coming soon | Sprints 3–4 | Import local games and work apps, identify their launcher or executable, and associate a profile. Show observed use and maintenance reminders on the app entry, with a review before opening its supported uninstaller. [Library and maintenance](technical-plan.md#local-library-and-online-catalog) |
| **Catalog & Downloads** | Coming soon | Sprints 5–6 | Browse verified sources and open official purchase or download links. Queue eligible downloads, show source and transfer status, and accept eligible links from the browser extension. [Catalog and downloads](roadmap.md#milestones-and-sprint-versions) |
| **Network** | Coming soon | Sprints 9–10 | Review per-profile connection rules, active and remembered decisions, and filter cleanup. Explain supported traffic policies and measured results. Offer Work Mode and Game Mode the same network policy capability once delivered. [Profile firewall](technical-plan.md#profile-firewall) |
| **Advanced Tools** | Coming soon | Sprints 7–8 | Locate Dev Mode and Danger Zone, review advanced actions before applying them, and prepare recovery records and bootable USB media. Show when a Windows restriction prevents an action. [Dev Mode and recovery](technical-plan.md#dev-mode-and-danger-zone) |

## Interaction states

| Step | What the user needs to see and control |
| --- | --- |
| Inspect | Identify the selected scope and report what is being measured. Show a clear way to start or retry. If information is unavailable, state the affected item and reason where known. |
| Preview | Show exactly which targets are selected and what will happen. Storage uses the candidate table and live totals. Work Mode and Game Mode use a session preview separating proposed changes, skipped targets, and protected dependencies. |
| Confirm and run | Storage requires a single permanent-deletion alert. Sessions use a deliberate activation and show launch or active state. Keep an applicable cancel or end action reachable during work. |
| Complete or restore | Show completed, skipped, failed, and pending items as applicable. Storage shows deletion outcomes. Work and Game sessions show restoration after ending or recovering the session. |

Work Mode and Game Mode share diagnostics, preview, activation, and restoration. Their profile inputs and launch or activation requirements are specific to the task. [Sprint 0 interaction reference](storage-cleanup.md#open-the-desktop-prototype)

## Review checks

- Open each of the seven destinations by mouse and keyboard. Check that the current destination is apparent and Storage Cleanup is ready at startup.
- Check that each upcoming destination explains its function and shows **Coming soon** in the workspace. Retain access to the surrounding navigation when switching destinations.
- Run the synthetic storage scan. Visit an upcoming destination and return, then check the selected scope, candidates, and cleanup state. Verify the confirmation scrim covers the complete client area, keyboard focus stays inside the alert, and cancellation preserves checked candidates.
- Check the shell at the minimum window size and when maximized. Verify that long paths and future descriptions stay readable, focus is visible, and the action buttons remain reachable. [Synthetic storage test case](../tests/storage-cleanup/test-case.md)
