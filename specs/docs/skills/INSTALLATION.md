# Skill Installation

The workspace-level installer is `../../scripts/install-codex-skills.ps1` when viewed from this specs repository's root directory.

Run it from the workspace root:

```powershell
cd D:\Projects\Chubb\ProtectYouClaimsWorkbench
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\install-codex-skills.ps1
```

Prerequisites: Codex CLI, Node.js 22.20+ / npm-npx, and `uv` for Graphify. Review `SKILLS-CATALOG.md` and `THIRD-PARTY-SKILL-POLICY.md` before installation. The script installs only selected project-scoped skills and the Diagram Design Codex plugin. Superpowers is installed interactively through Codex CLI `/plugins`.

The script does not generate Angular or .NET source code.
