# Contributing to daBeasto

Start with the [roadmap](docs/roadmap.md) to find the sprint that owns your proposed change. The project is in predevelopment. Build and run instructions will accompany the first application solution.

## Roles

| Role | Responsibility |
| --- | --- |
| Product owner | Prioritizes the backlog and validates the behavior and usability of each sprint. |
| Functional analyst | Writes user stories, defines acceptance criteria, and identifies dependencies across milestones. |
| Designer | Prepares Figma flows and interaction states for the selected stories. Include loading, error, and recovery states when the story needs them. |
| Developer | Implements the agreed behavior, documents platform dependencies, and supplies verification evidence. |
| QA | Checks the acceptance criteria, reproduces reported failures, and verifies compatibility, consumption, and recovery when affected. |

One contributor may fill several roles. Each sprint closes with an internal version, a QA review, and a usability review with the product owner.

## Propose and review a change

1. Identify the milestone and user story. Describe the expected behavior, the current behavior, and the conditions that demonstrate the change works.
2. For a design change, identify the affected Figma flow and provide access to the reviewers. For a Windows integration, explain the permissions, app dependencies, and recovery behavior that the change requires.
3. Keep the change focused on the story. In the pull request, link the story and summarize what changed, what was verified, and any known gaps. Include a measurement summary when the change affects resource usage. Use the [verification guide](docs/verification.md) for comparable results.
4. Write project documentation in English. Remove machine-specific paths, app inventory, and account information from reports shared in the public repository. Keep private design references and raw traces local.

For changes prepared by an assistant, the maintainer reviews the local changes and explicitly authorizes each push or equivalent upload before it happens.

## First contributions

- **Diagnostics.** Verify that CPU and memory samples remain useful when a process exits between samples.
- **Profiles.** Describe a real work environment or game launch flow and identify the tools, services, and peripherals that must stay available.
- **QA.** Define a repeatable workload and record the test configuration so another contributor can run the same comparison.
- **Library and catalog.** Propose an import workflow or a verified source with permission to use its metadata and downloads. Check the target sprint before implementing it.
