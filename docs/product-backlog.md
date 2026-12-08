# daBeasto product backlog

daBeasto targets Windows 11 x64. Use this backlog to find the story for a feature, its delivery milestone, and the evidence required for review. The [roadmap](roadmap.md#milestones-and-sprint-versions) gives the sprint and version targets. The [technical plan](technical-plan.md#architecture) covers Windows integration, and the [verification guide](verification.md) covers test evidence.

## Product map

| Desktop destination | Capability | Milestone and sprint | Stories | Status |
| --- | --- | --- | --- | --- |
| Desktop shell | Stable navigation and upcoming feature views | M1 · Sprint 0 | [M1-11](milestone-1-backlog.md#m1-11--navigate-the-desktop-product) | Low-fidelity prototype |
| Storage Cleanup | Selective local and USB cleanup | M1 · Sprint 0 | [ST-01](storage-cleanup.md#st-01--choose-the-scan-scope), [ST-02](storage-cleanup.md#st-02--review-automatic-selections-and-their-size), [ST-03](storage-cleanup.md#st-03--confirm-and-apply-a-reviewed-cleanup) | Desktop and CLI prototype. Verify on physical USB media before shipping. |
| Work Mode and Game Mode | Shared diagnostics and baseline | M1 · Sprint 0 | [M1-01](milestone-1-backlog.md#m1-01--see-resource-usage), [M1-02](milestone-1-backlog.md#m1-02--walk-through-a-session-in-figma), [M1-03](milestone-1-backlog.md#m1-03--establish-a-repeatable-baseline) | Session flow designed in Figma. Runtime diagnostics and measured baseline planned. |
| Work Mode | Work profiles and temporary adjustments | M1 · Sprint 1 | [M1-04](milestone-1-backlog.md#m1-04--configure-a-work-mode-environment), [M1-05](milestone-1-backlog.md#m1-05--preview-profile-changes), [M1-06](milestone-1-backlog.md#m1-06--run-and-monitor-a-work-mode-session), [M1-07](milestone-1-backlog.md#m1-07--end-a-session-and-restore-its-settings) | Planned |
| Game Mode | Per-game profiles and temporary adjustments | M1 · Sprint 2 | [M1-08](milestone-1-backlog.md#m1-08--set-up-a-game-mode-profile), [M1-09](milestone-1-backlog.md#m1-09--play-and-end-the-game-mode-session), [M1-10](milestone-1-backlog.md#m1-10--review-the-optimizer-against-the-baseline) | Planned |
| App Library | Local library and app maintenance | M2 · Sprints 3–4 | [LIB-01](#lib-01--import-a-local-library), [LIB-02](#lib-02--launch-a-library-entry-with-a-profile), [MNT-01](#mnt-01--identify-installed-apps), [MNT-02](#mnt-02--review-inactivity-reminders), [MNT-03](#mnt-03--uninstall-a-confirmed-app) | Planned |
| Catalog & Downloads | Verified catalog, download queue, and browser handoff | M3 · Sprints 5–6 | [CAT-01](#cat-01--browse-verified-listings), [DL-01](#dl-01--manage-authorized-downloads), [DL-02](#dl-02--hand-off-an-eligible-browser-link) | Planned |
| Network | Profile firewall and traffic prioritization | M5 · Sprints 9–10 | [NET-01](#net-01--activate-a-profile-firewall), [NET-02](#net-02--decide-connection-access), [NET-03](#net-03--remove-temporary-connection-rules), [NET-04](#net-04--evaluate-traffic-prioritization) | Planned. Traffic prioritization is an evaluation. |
| Advanced Tools | Dev Mode and Danger Zone | M4 · Sprint 7 | [DEV-01](#dev-01--enable-and-use-dev-mode), [ST-04](storage-cleanup.md#st-04--select-risk-items-in-dev-mode) | Planned |
| Advanced Tools | Bootable recovery and launch control evaluation | M4 · Sprint 8 | [REC-01](#rec-01--prepare-a-recovery-usb), [REC-02](#rec-02--restore-settings-offline), [DEV-02](#dev-02--evaluate-application-launch-controls) | Planned. Launch control is an evaluation. |

The storage prototype covers user-selected local volumes and USB paths, folder exclusions, Standard and Deep scan, green eligible and red risk results, selection totals, and one modal confirmation before permanent cleanup. Settings-based persistence of exclusions and Dev Mode selection of risk items are later work. Use the [disposable storage test case](../tests/storage-cleanup/test-case.md) before trying the prototype on a different scope.

The session criteria in [Milestone 1](milestone-1-backlog.md) remain the source for profile setup, preview, activation, dependency preservation, restoration after interruption, and comparison with the baseline.

## Milestone 2 · Local library and app maintenance

### LIB-01 | Import a local library

**Sprint 3.** As a user, I want to find my installed games and work tools from selected local folders so I can keep them in one library.

- Review discovered entries, confirm the executable or normal launcher, and save the accepted entries. Report an ambiguous, missing, or moved launch target so it can be corrected.

### LIB-02 | Launch a library entry with a profile

**Sprint 3.** As a user, I want to associate a Work Mode or Game Mode profile with a library entry so I can start it with the tools and dependencies I need.

- Launch through the confirmed route and use the session preview and recovery rules from Milestone 1. Report a failed or canceled launch and restore temporary changes if the profile was already applied.

### MNT-01 | Identify installed apps

**Sprint 3.** As a user, I want a view of installed apps eligible for maintenance so I can identify software I might remove later.

- Identify each maintenance entry unambiguously. Exclude Windows components and shared runtimes from uninstall suggestions.

### MNT-02 | Review inactivity reminders

**Sprint 4.** As a user, I want to set an inactivity threshold and reminder window so daBeasto can surface apps I may no longer use.

- Track observed interactive use locally after opt-in. Show unknown status when there is insufficient history. A reminder identifies the app and last observed use and lets the user review, defer, or dismiss it.

### MNT-03 | Uninstall a confirmed app

**Sprint 4.** As a user, I want to confirm and start removal of a specific installed app from the maintenance view.

- Use a supported Windows uninstall route for the identified app, with Windows Installed Apps as the fallback. Record removal after verifying the outcome and report a canceled or failed attempt.

## Milestone 3 · Online catalog and downloads

### CAT-01 | Browse verified listings

**Sprint 5.** As a user, I want to find games and work apps from verified sources so I can identify a title and reach its authorized download or official store.

- Show names, artwork where authorized, source attribution, and official purchase or download links. Show unavailable sources and expired links when relevant.

### DL-01 | Manage authorized downloads

**Sprint 6.** As a user, I want to queue an eligible download and see its progress so I can manage transfers from daBeasto.

- Show the source, target file, status, and cancellation outcome. Provide pause and resume where the supported source permits them. Report failed and expired transfers.

### DL-02 | Hand off an eligible browser link

**Sprint 6.** As a user, I want a browser extension to send a supported download link to daBeasto so I can manage it in the same queue.

- Validate the source and URL against the supported download policy before accepting the handoff. Report unsupported links without creating a transfer.

## Milestone 4 · Dev Mode and recovery

### DEV-01 | Enable and use Dev Mode

**Sprint 7.** As an advanced user, I want to enable manual process controls in **Settings > Danger Zone** and review the impact of each requested action.

- Keep the setting off by default. Identify the target, explain the effect, and request specific confirmation for a critical process action. Offer temporary priority changes, normal close where supported, and a confirmed stop where Windows allows it. Report denied actions and restore temporary priority changes.
- Use [ST-04](storage-cleanup.md#st-04--select-risk-items-in-dev-mode) for the separate permission to select red Deep scan candidates.

### REC-01 | Prepare a recovery USB

**Sprint 8.** As a user, I want recovery records available from a bootable USB so I can reverse daBeasto changes if Windows cannot start.

- Record the original and intended values for each startup-affecting persistent change before applying it. Tie the record to the Windows installation and support export to the recovery USB.

### REC-02 | Restore settings offline

**Sprint 8.** As a user with a damaged startup configuration, I want to preview and reverse the recorded changes from the recovery USB so I can start Windows again.

- Boot the standalone recovery utility in Windows PE. Validate the selected installation and the record, prompt the user to unlock a locked BitLocker volume, and revert matching changes. Verify independent startup, interruption and retry behavior, and the return to normal Windows startup.

### DEV-02 | Evaluate application launch controls

**Sprint 8 · Evaluation.** As an advanced user, I want the project to determine whether eligible third-party apps can be prevented from launching with a reliable rollback path.

- Document supported Windows mechanisms, access requirements, application scope, and rollback behavior. A startup-affecting control requires verified offline rollback before release.

## Milestone 5 · Profile firewall and traffic prioritization

### NET-01 | Activate a profile firewall

**Sprint 9.** As a user, I want an optional outbound firewall for Work Mode or Game Mode so I can limit connection access during that session.

- Preview the applications and dependencies that retain access. Preserve the networking services and LAN, VPN, or peripherals required by the configured session. Respect the existing Windows network policy.

### NET-02 | Decide connection access

**Sprint 9.** As a user, I want to allow or block an app that requests access while a profile is active and optionally remember that decision.

- Identify the application in the prompt and block its outbound attempts pending a decision. Apply remembered choices to later instances of the app in that profile and let the user edit or clear them.

### NET-03 | Remove temporary connection rules

**Sprint 9.** As a user, I want temporary access grants and filters to be removed when they are no longer needed.

- Track application and dependency lifetimes. Revoke grants when the last tracked instance exits unless a still-active application needs a shared dependency. Remove session rules after normal exit, activation failure, or an interrupted session.

### NET-04 | Evaluate traffic prioritization

**Sprint 10 · Evaluation.** As a user, I want evidence that a supported traffic policy can improve latency or throughput for the active session.

- Compare latency, jitter, and throughput under competing traffic. Evaluate outbound limits and prioritization, including which parts of the network honor the policy and what the local PC can influence.

## Shared experience

Use the [prototype direction in the roadmap](roadmap.md#design-direction-for-the-prototype) for the approved visual and interaction foundations. The public landing page remains a [separate proposed repository](roadmap.md#repositories).

### UX-01 | Choose an appearance theme

**Visual design pass · Sprint to be assigned.** As a user, I want to choose a built-in appearance theme so the desktop suits my preference.

- Apply a theme consistently across the shell and feature views. Keep the navigation, actions, and readable focus and warning states consistent across themes. The initial low-fidelity prototype uses standard Windows controls.
