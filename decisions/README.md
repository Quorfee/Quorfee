# Quorfee's decision records

Quorfee's own architecture decisions (ADRs), written for Features [M0-02](../backlog/features/M0-02.md) and [M0-04](../backlog/features/M0-04.md). Each one has its options, their trade-offs and a recommendation. It is **proposed** until the owner accepts it by approving the pull request that adds it.

> They sit in `decisions/`, the suite's decision log ([ADR 0009](0009-suite-and-app-repository-layouts.md)). They use field lines until the decision log's check lands (M2-06), and then move to front matter ([ADR 0004](0004-document-formats.md)).

| ADR | Decision | Task | Status |
|---|---|---|---|
| [0001](0001-core-and-cli-language.md) | Quorfee's own core and CLI implementation language | M0-02.T1 | Accepted |
| [0002](0002-requirements-language.md) | The technology-free requirements and model language | M0-02.T2 | Accepted |
| [0003](0003-adapter-mechanism.md) | The adapter mechanism: packaging, protocol, change in place, versioning and swapping | M0-02.T2 | Accepted |
| [0004](0004-document-formats.md) | Document formats, schemas and ids | M0-02.T3 | Accepted |
| [0005](0005-roles-and-responsibilities-format.md) | The role manifest and responsibility catalogue formats | M0-02.T3 | Accepted |
| [0006](0006-rules-expression.md) | How rules are expressed and checked | M0-02.T3 | Accepted |
| [0007](0007-ai-provider-abstraction.md) | The AI provider abstraction | M0-02.T3 | Accepted |
| [0008](0008-quorfee-repository-layout.md) | Quorfee's own repository layout and dependency rule | M0-02.T3 | Accepted |
| [0009](0009-suite-and-app-repository-layouts.md) | Suite and app repository layouts, and how apps inherit | M0-02.T3 | Accepted |
| [0010](0010-repository-capability.md) | The repository capability contract | M0-02.T3 | Accepted |
| [0011](0011-reference-technology-profiles.md) | The two reference technology profiles | M0-02.T4 | Accepted |
| [0012](0012-licensing-and-embedding.md) | Licensing and the embedding model | M0-04.T1 | Accepted |
| [0013](0013-purging-recorded-history.md) | Purging information revealed by accident from recorded history (supersedes ADR 0010 in part) | M2-09.T1 | Proposed |
