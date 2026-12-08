# daBeasto

daBeasto is a Windows 11 utility in development for storage cleanup, work and game sessions, and software maintenance. Its desktop shell gives each feature a fixed place as the product grows.

- **Work Mode** reduces background resource contention across a work environment and keeps the applications and supporting processes required for that workflow available.
- **Game Mode** focuses on frame pacing while preserving connectivity and peripherals.

## Project status

Storage Cleanup is the first functional destination. The desktop prototype and command-line tool scan local and USB storage, honor folder exceptions, and show selection counts and estimated space before confirmed cleanup. The six upcoming destinations open information about their planned capabilities. The [product backlog](docs/product-backlog.md) tracks implementation and verification status.

## Run the desktop prototype

From the repository root in PowerShell 7.6 on Windows, launch the prototype with a fresh synthetic storage fixture.

```powershell
pwsh -NoProfile -Sta -File tests/storage-cleanup/Start-StorageDesktop.ps1 -TestFixture
```

For SDK development, open [daBeasto.slnx](daBeasto.slnx) with .NET 10 tooling. See [desktop testing](tests/storage-cleanup/test-case.md) for the walkthrough.

## Contributor documentation

| Document | What it covers |
| --- | --- |
| [Contributing](CONTRIBUTING.md) | Team roles, how to propose a change, and what to include in a review. |
| [Roadmap](docs/roadmap.md) | Milestones and version targets. |
| [Product backlog](docs/product-backlog.md) | Feature inventory, story IDs, acceptance criteria, and delivery status. |
| [Desktop experience](docs/desktop-experience.md) | Navigation, screen outline, and workflow for each destination. |
| [Software architecture](docs/architecture.md) | Project boundaries, ownership, dependencies, and delivery rules. |
| [Milestone 1 backlog](docs/milestone-1-backlog.md) | Stories and acceptance criteria for diagnostics, Work Mode, and Game Mode. |
| [P0 storage cleanup](docs/storage-cleanup.md) | Cleanup requirements, folder exceptions, approval rules, and commands. |
| [Technical plan](docs/technical-plan.md) | Windows architecture, stack decision, and feature behavior. |
| [Verification](docs/verification.md) | Performance measurements, compatibility checks, and recovery scenarios. |

Project documentation is written in English.
