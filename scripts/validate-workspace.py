from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
REPOS = [
    "protectyou-claims-workbench-specs",
    "protectyou-claims-workbench-frontend",
    "protectyou-claims-workbench-backend",
]
REQUIRED = [
    "AGENTS.md",
    "README.md",
    ".agents/skills",
]

errors = []
for repo in REPOS:
    base = ROOT / repo
    if not base.is_dir():
        errors.append(f"Missing repository directory: {repo}")
        continue
    for item in REQUIRED:
        if not (base / item).exists():
            errors.append(f"{repo}: missing {item}")

spec = ROOT / REPOS[0]
for rel in [
    "docs/00-product/PRD.md",
    "docs/01-requirements/REQUIREMENTS.md",
    "docs/05-architecture/HIGH-LEVEL-DESIGN.md",
    "docs/05-architecture/diagrams/system-context.mmd",
    "docs/06-api/openapi.yaml",
    "docs/09-governance/AI-WORKING-JOURNAL.md",
]:
    if not (spec / rel).is_file():
        errors.append(f"Specs repo: missing {rel}")

# Initial package contains no implementation sources by design.
for suffix in (".cs", ".ts", ".tsx", ".js", ".html"):
    found = [p for p in ROOT.rglob(f"*{suffix}") if ".git" not in p.parts]
    if found:
        errors.append(f"Found implementation source {suffix}; this bootstrap must remain spec-only.")

skill_files = list((ROOT / ".agents/skills").glob("*/SKILL.md"))
if len(skill_files) < 10:
    errors.append(f"Expected 10+ project-specific skills; found {len(skill_files)}")

if errors:
    print("WORKSPACE VALIDATION FAILED")
    for error in errors:
        print(f"- {error}")
    sys.exit(1)

print("WORKSPACE VALIDATION PASSED")
print(f"Root: {ROOT}")
print(f"Local project-specific skills: {len(skill_files)}")
print("Application source code: not generated (specification-first phase only).")
