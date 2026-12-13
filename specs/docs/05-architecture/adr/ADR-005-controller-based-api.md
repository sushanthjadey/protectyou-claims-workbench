# ADR-005: Use MVC Controllers for the Backend HTTP API

- **Status:** Accepted by the user on 2026-12-14.
- **Context:** The backend API had route behavior distributed across Minimal API mapping classes and a large composition-root OpenAPI configuration. The user requested a controller-based, well-organized codebase that is easier to read and maintain.
- **Decision:** Implement business HTTP operations as ASP.NET Core MVC controllers, grouped by capability (claims, lifecycle, communications, documents and workbench). Controllers handle HTTP binding, validation and response mapping; application services retain use-case behavior. Preserve canonical routes and operation IDs. Map controllers only in Development until production authentication is configured. Keep `/health` as the ASP.NET Core health-check endpoint.
- **Alternatives:** Continue with Minimal APIs; use a hybrid of controllers and Minimal APIs for business operations.
- **Consequences:** Controllers provide a consistent place for route metadata and HTTP behavior, with a small amount of MVC-specific binding/OpenAPI configuration. Integration tests must verify generated OpenAPI and behavior against the canonical contract. No endpoint definitions or application use cases change as part of this decision.
- **Revisit when:** Production authentication, authorization policy, or a materially different API hosting requirement is approved.
