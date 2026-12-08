# Milestone 1 backlog

Milestone 1 delivers the Windows 11 x64 storage cleanup and session optimizer. The [P0 storage stories](storage-cleanup.md) come first. The session work starts with read-only diagnostics, then adds Work Mode for a set of work applications and Game Mode for a specific game and its dependencies. See the [roadmap](roadmap.md) for versions and the [verification guide](verification.md) for measurement and test procedures.

For this first increment, plan for one active profile at a time. The automatic adjustment in these stories is a reversible reduction in priority for selected background processes.

| Sprint | Version | Review outcome |
| --- | --- | --- |
| 0 | `0.0.1` | Demonstrate P0 storage cleanup and the desktop shell, then the diagnostic build, session flow, and baseline. |
| 1 | `0.1.0` | Demonstrate a Work Mode session from profile setup to restoration. |
| 2 | `0.2.0` | Demonstrate a Game Mode session through normal game launch, play, and exit. |

## Sprint 0

### P0 | Selective storage cleanup

Deliver [ST-01 through ST-03](storage-cleanup.md) before the remaining Sprint 0 engineering work. Review the scope, scan mode, and folder exceptions first. In [ST-02](storage-cleanup.md#st-02--review-automatic-selections-and-their-size), the candidate table is the review surface and Deep scan risk rows are informational. In [ST-03](storage-cleanup.md#st-03--confirm-and-apply-a-reviewed-cleanup), test one modal confirmation and permanent removal of exactly the approved items. [ST-04](storage-cleanup.md#st-04--select-risk-items-in-dev-mode) belongs to Milestone 4.

### M1-01 | See resource usage

**Story.** As a Windows user, I want to see which running applications consume CPU and memory so I can identify resource contention during my work or game.

- The diagnostic lists identifiable applications and processes and shows measured CPU and working-set memory with units and a sample time.
- If an application contains multiple identifiable processes, the diagnostic lets the user see which processes are included.
- An inaccessible metric displays as unavailable. A process that exits between samples does not stop the diagnostic from refreshing the rest of the view.
- QA verifies that starting, refreshing, and closing the diagnostic performs read-only inspection. Visible refreshes pause while the window is minimized and resume when the window is restored.

### M1-02 | Walk through a session in Figma

**Story.** As the product owner, I want to try the diagnostic and profile flow in Figma so I can validate what users understand before the session controls are implemented.

- The prototype connects diagnostics, profile preview, a simulated active session, and the end-session action.
- In the preview, the reviewer can tell which background applications would be adjusted and which work or game dependencies would be preserved.
- The flow shows an unavailable diagnostic metric and a skipped adjustment so those states can be reviewed before development.
- The designer uses the [prototype direction](roadmap.md#design-direction-for-the-prototype) and presents the flow to the product owner for the sprint review.

### M1-03 | Establish a repeatable baseline

**Story.** As a QA reviewer, I want reproducible measurements for a work task, a game scene, and the diagnostic so I can judge whether later releases deliver a meaningful change.

- The record describes a work environment, the representative task and inputs, a repeatable game scene, the Windows build, the hardware, and the power settings.
- QA records work completion time and game frame times in the usual PC configuration. The diagnostic's own startup, visible idle, and minimized idle costs are measured separately.
- Another reviewer can repeat the measurements with the recorded steps and distinguish missing data from a recorded value. The team uses the baseline to set measurable targets. [Performance procedure](verification.md#performance-baseline)

### M1-11 | Navigate the desktop product

**Story.** As a desktop user, I want one stable place for each planned feature so I can find available tools and understand what will come next.

- Open on Storage Cleanup. The same sidebar provides Work Mode, Game Mode, App Library, Catalog & Downloads, Network, and Advanced Tools in that order.
- Each upcoming destination has a **Coming soon** view with its planned capabilities and sprint scope. Opening it runs no feature operations.
- Navigating away from Storage Cleanup preserves its scope, results, selection, and any operation in progress. The permanent-deletion alert blocks the workspace and sidebar while awaiting confirmation.
- Keep the selected destination apparent and each destination available from the keyboard. QA checks the minimum 1100 × 680 window and a maximized layout. [Desktop experience](desktop-experience.md)

## Sprint 1

### M1-04 | Configure a Work Mode environment

**Story.** As a user who works across several applications, I want to save the tools and supporting processes my environment needs so I can activate them as one Work Mode profile.

- The user can name, save, and edit a Work Mode profile with several work applications, their supporting processes, and a selection of background applications eligible for adjustment. The profile is available after daBeasto restarts.
- The profile stores an identifiable executable or application for each selection. A missing or ambiguous target is displayed as such and is skipped until resolved.
- A protected application or dependency takes precedence over a background adjustment, and critical Windows processes are excluded from standard profile actions. QA verifies this with a work application selected in both groups and a critical process selected for adjustment.

### M1-05 | Preview profile changes

**Story.** As a user about to start a session, I want to preview the proposed adjustments so I can check their effect on the tools I need.

- The preview shows the profile, protected applications and dependencies, proposed priority adjustments, and skipped targets with their reasons.
- Canceling or returning to edit the profile leaves the machine as it was before the preview.
- At activation, daBeasto checks that the targets still match the preview. If a process has exited, been replaced, or become ineligible, the result reports it as skipped and leaves the replacement process alone.

### M1-06 | Run and monitor a Work Mode session

**Story.** As a user starting work, I want to apply the previewed profile and see what succeeded so I can continue working with my environment available.

- After the user activates the profile, daBeasto records the original priority before making each change and applies only the eligible changes shown in the preview.
- The active session shows which changes it applied and which it skipped. If all actions are skipped, the session reports zero applied adjustments.
- If activation fails partway through, daBeasto attempts to undo its changes and reports any restoration still pending. If the original settings cannot be recorded, the corresponding adjustment is left unapplied.
- If a session is already active, the interface shows that session and asks the user to end it before applying another profile.

### M1-07 | End a session and restore its settings

**Story.** As a user finishing a session, I want daBeasto to undo the changes it made so my PC can return to its previous configuration.

- Ending a session restores each recorded priority where the same process still exists and its current priority still matches the value applied by daBeasto.
- QA verifies that a process with a reused PID and a process whose setting was changed independently are both left alone. The session summary distinguishes restored, skipped, and pending items.
- If daBeasto exits unexpectedly, the next launch detects the interrupted session and retries any applicable restoration from its recovery record. A second recovery pass leaves already restored settings intact.

## Sprint 2

### M1-08 | Set up a Game Mode profile

**Story.** As a player, I want a profile for a specific game and its dependencies so I can reduce background contention and launch through the route I already use.

- The user can save a per-game profile with its normal launch entry, a way to identify the game process, and the supporting applications and processes to preserve.
- A preview shows proposed adjustments and the game dependencies covered by the profile. The test setup includes the title's launcher and any required networking, audio, controllers, or voice tools.
- Activating the profile uses the configured normal launch route. The user can cancel while waiting for the game. If the launch fails or is canceled, daBeasto reports the outcome and restores any temporary adjustments it applied for that launch.

### M1-09 | Play and end the Game Mode session

**Story.** As a player, I want the profile to remain active for the game session and restore its settings when I finish so I can return to normal use without a second cleanup step.

- The session distinguishes launching from active play. With a supported online title, QA verifies joining an online session and using audio and controllers while the profile is active.
- The user can end Game Mode manually. The profile also ends when the last game process tracked for the session exits, even if its launcher remains open.
- Game Mode uses the same recovery behavior as [M1-07](#m1-07--end-a-session-and-restore-its-settings). QA covers a normal exit, an interrupted daBeasto session, and a launcher that stays open.

### M1-10 | Review the optimizer against the baseline

**Story.** As the product owner, I want a repeatable comparison with the profiles active so I can judge the improvement and whether each environment remains usable.

- QA alternates runs with and without Work Mode and Game Mode using the workloads defined in M1-03. The report includes work completion time, the distribution of game frame times, and daBeasto's own resource cost.
- The report records whether the supporting tools stayed usable, including network play for the online test title. A recipe for another PC includes the same test steps and identifies any hardware or software dependencies.
- The sprint review distinguishes a measured improvement, an inconclusive result, and a regression based on variation across runs. It records compatibility results separately from performance results.
