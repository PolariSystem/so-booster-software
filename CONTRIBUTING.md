# Contributing to daBeasto

Find the story in the [product backlog](docs/product-backlog.md) and its sprint in the [roadmap](docs/roadmap.md). Read the relevant module boundary in the [architecture](docs/architecture.md) and its UX in the [desktop experience](docs/desktop-experience.md). [AGENTS.md](AGENTS.md) gives the same starting points to assistants working in the repository.

## Roles

| Role | Responsibility |
| --- | --- |
| Product owner | Prioritizes the backlog and validates the behavior and usability of each sprint. |
| Functional analyst | Writes user stories, defines acceptance criteria, and identifies dependencies across milestones. |
| Designer | Prepares Figma flows and interaction states for the selected stories. Include loading, error, and recovery states when the story needs them. |
| Developer | Implements the agreed behavior, documents platform dependencies, and supplies verification evidence. |
| QA | Checks the acceptance criteria, reproduces reported failures, and verifies compatibility, consumption, and recovery when affected. |

One contributor may fill several roles. Each sprint closes with an internal version, a QA review, and a usability review with the product owner.

## Handoff

| Handoff | Include |
| --- | --- |
| Functional analyst to designer and developer | Story ID, acceptance criteria, and dependencies. |
| Designer to developer | Destination, interaction states, and relevant Figma node or desktop spec. |
| Developer to QA | What changed, the entry point, and any conditions needed to exercise it safely. |
| QA to product owner | Fixture or hardware used, observed results against the criteria, and any remaining verification. |

## Propose and review a change

1. Identify the milestone and user story. Describe the expected behavior, the current behavior, and the conditions that demonstrate the change works.
2. For a design change, identify the affected Figma flow and provide access to the reviewers. For a Windows integration, explain the permissions, app dependencies, and recovery behavior that the change requires.
3. Keep the change focused on the story. In the pull request, link the story and summarize what changed, what was verified, and any known gaps. Include a measurement summary when the change affects resource usage. Use the [verification guide](docs/verification.md) for comparable results.
4. Write project documentation in English. Remove machine-specific paths, app inventory, and account information from reports shared in the public repository. Keep private design references and raw traces local.

For changes prepared by an assistant, the maintainer reviews the local changes and explicitly authorizes each push or equivalent upload before it happens.

## Verification

Use the .NET 10 SDK on Windows for a full solution build.

```powershell
dotnet build daBeasto.slnx
```

Run the desktop prototype or the automated checks with a disposable fixture. The PowerShell 7.6 commands compile the relevant sources and exercise the Windows integration without requiring an SDK build.

```powershell
pwsh -NoProfile -Sta -File tests/storage-cleanup/Start-StorageDesktop.ps1 -TestFixture
pwsh -NoProfile -Sta -File tests/storage-cleanup/Start-StorageDesktop.ps1 -VerifyLayout
pwsh -NoProfile -File tests/storage-cleanup/Verify-StorageCleanup.ps1
```

Use the [storage test case](tests/storage-cleanup/test-case.md) and [verification guide](docs/verification.md) for scenario details and physical-device checks.

## First contributions

- **Diagnostics.** Verify that CPU and memory samples remain useful when a process exits between samples.
- **Profiles.** Describe a real work environment or game launch flow and identify the tools, services, and peripherals that must stay available.
- **QA.** Define a repeatable workload and record the test configuration so another contributor can run the same comparison.
- **Library and catalog.** Propose an import workflow or a verified source with permission to use its metadata and downloads. Check the target sprint before implementing it.
