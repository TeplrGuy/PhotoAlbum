# Assessment Overview

## Supplementary documents

- [Architecture diagram](architecture-diagram.md) — application components and their relationships.
- [Dependency map](dependency-map.md) — project and package dependencies.
- [API and service contracts](api-service-contracts.md) — endpoints and service interactions.
- [Data architecture](data-architecture.md) — persistence, data model, and storage.
- [Configuration inventory](configuration-inventory.md) — application and deployment settings.
- [Business workflows](business-workflows.md) — principal user journeys and operations.

## Assessment limitations

- The core analyzer could not find MSBuild when processing either project, so build-dependent coverage may be incomplete.
- SQL readiness and sizing could not be assessed: local SQL assessment requires a Windows host with access to the server.
