# Backend Security Review — 2026-12-14

## Scope and method

Independent read-only review of the backend against `specs/docs/05-architecture/SECURITY-ARCHITECTURE.md`, `specs/docs/07-security/THREAT-MODEL.md`, the backend `AGENTS.md`, and the local security and .NET review skills. Areas reviewed: authorization, input validation, injection, exception handling, sensitive information, secrets, document storage, dependencies, concurrency and transaction consistency. This is an application security review, not a certification.

## Findings and disposition

### Medium — Development endpoints use a fixed identity and have no caller authentication

All business controllers use the fixed `demo-adjuster` context. The host maps controllers only in Development, and the approved architecture explicitly reserves this identity for local synthetic-data use. A reachable Development instance still grants its entire assigned-claim scope to any caller. No production identity provider or production business routes are present.

**Disposition:** Retained as an environment and deployment risk. Do not expose Development instances to untrusted networks or real claimant data. Production identity and policy remain an architecture decision; no identity provider was invented in this change.

Evidence: `backend/src/ProtectYou.Claims.Api/Claims/ClaimsController.cs`; `backend/src/ProtectYou.Claims.Api/Program.cs`; `specs/docs/05-architecture/SECURITY-ARCHITECTURE.md`.

### Low — Communications accepted a body without an endpoint-specific request-size ceiling

The canonical request has bounded `subject` and `summary` values but leaves `channel` and `repairerReference` without maximum lengths. The endpoint previously had no action-level request-size ceiling.

**Correction:** Set a 64 KiB request-size limit on communication creation. This limits aggregate input without changing the canonical field schema. Added a regression test asserting that the action publishes the expected request-size metadata. The TestServer integration host does not enforce Kestrel's body-size feature, so the test checks endpoint metadata; runtime enforcement is provided by the deployed ASP.NET Core server.

Evidence: `backend/src/ProtectYou.Claims.Api/Claims/ClaimCommunicationsController.cs`; `backend/tests/ProtectYou.Claims.IntegrationTests/ClaimCommunicationApiTests.cs`.

### Informational — Document signature checks do not detect malware or fully parse files

Uploads use an extension/media allowlist, size limits and basic signature checks; they are stored privately under generated keys, and downloads are authorized and returned as attachments with `nosniff`. These checks do not establish that a file is benign. The threat model already records malware scanning/quarantine as unresolved.

**Disposition:** Residual risk documented; no scanner was present or claimed. Decide scanning/quarantine before production document handling.

### No finding — Document authorization/write concurrency

The upload service rechecks claim assignment when loading the claim. Adding a document advances the claim aggregate version; `SaveChangesAsync` writes the metadata and versioned aggregate update in one EF transaction. A concurrent reassignment changes that version, so the upload write conflicts and the service compensates the stored file. This is stronger than the initial static-review concern; no additional transaction change was warranted.

### No finding — Injection, storage traversal, or exception disclosure in reviewed paths

Queries use EF Core expressions or parameterized interpolated SQL. Storage paths derive from validated server-generated GUID keys, not client filenames. Storage roots are configured outside the web root. Error responses use Problem Details, and reviewed compensation logs include an opaque storage key and exception type rather than file contents or claimant data.

## Scan report

Commands and outcomes from 2026-12-14:

| Scan | Command / method | Result |
|---|---|---|
| NuGet dependency advisories | `dotnet list ProtectYou.Claims.sln package --vulnerable --include-transitive --no-restore` | Passed against configured NuGet sources; all six projects reported no vulnerable packages. |
| Build/analyzer diagnostics | `dotnet build ProtectYou.Claims.sln --no-restore --verbosity quiet` | Passed; 0 warnings and 0 errors. |
| .NET analyzer verification | `dotnet format analyzers ProtectYou.Claims.sln --verify-no-changes --no-restore --verbosity quiet` | Passed. |
| SDK style verification | `dotnet format style ProtectYou.Claims.sln --verify-no-changes --no-restore --verbosity quiet` | Passed. |
| Tracked-text secret heuristic | Scanned tracked text files for private-key blocks, AWS access-key IDs, GitHub tokens and credential-like assignments; `.env` files excluded because they are ignored/untracked. | No live credential was identified. Three matches were examples: a deliberately fake API key in the code-review skill and placeholder connection-string examples in README/PATCH-INSTRUCTIONS. This heuristic does not inspect Git history and is not equivalent to Gitleaks/TruffleHog. |
| Dedicated SAST / secret scanner | Checked for `gitleaks`, `trivy`, `semgrep`, `osv-scanner`, and `codeql`; none are installed. | Not run; no dedicated source or history scan evidence is available. |

## Verification and remaining decisions

- Focused regression test: `Communications_Create_DeclaresRequestSizeLimit` — passed. Full `dotnet test ProtectYou.Claims.sln --no-restore --verbosity quiet` passed: 43 unit and 47 integration tests, 0 failed.
- CSharpier check passed for both changed C# files; `git diff --check` passed.
- A first attempt to test Kestrel body rejection through ASP.NET Core TestServer returned 201 because TestServer does not enforce the Kestrel request-size feature. That unsuitable behavior test was replaced with a metadata regression test; it is not counted as a passing runtime rejection test.
- Production authentication, Development network isolation, malware scanning/quarantine and a dedicated secret/SAST scan remain open. No production security certification is claimed.
