# daBeasto workspace instructions

- Start with the [README](README.md), then look up the story in the [product backlog](docs/product-backlog.md). The [roadmap](docs/roadmap.md) determines delivery order, and the [architecture](docs/architecture.md) describes ownership and dependency direction.
- Preserve unrelated work in the working tree. Keep project documentation, story titles, and verification evidence in English.
- Use the functional analyst, designer, developer, and QA responsibilities in the [contribution guide](CONTRIBUTING.md). Share story IDs and acceptance criteria at handoff.
- Keep desktop navigation independent of feature implementation. Put Windows operations behind their owning feature and keep them out of WPF and placeholder views.
- Use [disposable fixtures and verification commands](CONTRIBUTING.md#verification) for cleanup and system changes. Keep machine-specific paths, raw traces, private graphics, and test data out of public changes.
- The maintainer reviews the local work and explicitly authorizes each push or equivalent GitHub upload.
