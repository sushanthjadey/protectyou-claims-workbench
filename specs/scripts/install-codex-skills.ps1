[CmdletBinding()]
param(
    [switch]$SkipExternalSkills,
    [switch]$SkipGraphify,
    [switch]$SkipImpeccable,
    [switch]$SkipMattPocock,
    [switch]$SkipDiagramPlugin
)

$ErrorActionPreference = "Stop"
$WorkspaceRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$FrontendRepo = Join-Path $WorkspaceRoot "protectyou-claims-workbench-frontend"
$SpecsRepo = Join-Path $WorkspaceRoot "protectyou-claims-workbench-specs"

function Invoke-Checked {
    param([string]$Command, [string[]]$Arguments)
    Write-Host "`n> $Command $($Arguments -join ' ')" -ForegroundColor Cyan
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Command failed with exit code $LASTEXITCODE`: $Command $($Arguments -join ' ')"
    }
}

function Install-Skill {
    param([string]$Repository, [string]$Skill, [string]$TargetPath)
    Push-Location $TargetPath
    try {
        Invoke-Checked "npx" @("skills@latest", "add", $Repository, "--skill", $Skill, "-a", "codex", "-y")
    }
    finally {
        Pop-Location
    }
}

Write-Host "Workspace: $WorkspaceRoot" -ForegroundColor Green
Write-Host "This script installs skills/tools only. It does not create application code." -ForegroundColor Yellow
Write-Host "Review third-party source, terms and package commands before proceeding." -ForegroundColor Yellow

if (-not $SkipExternalSkills) {
    $nodeCommand = Get-Command node -ErrorAction SilentlyContinue
    if (-not $nodeCommand) {
        throw "Node.js is required by the skills CLI. Install a supported Node.js release (22.20+), then rerun this script."
    }
    $nodeVersionText = (& node --version).Trim().TrimStart("v")
    $nodeVersion = [version]$nodeVersionText
    if ($nodeVersion -lt [version]"22.20.0") {
        throw "Node.js 22.20 or later is required by the current Skills CLI. Detected $nodeVersionText."
    }
    # Discovery / design craft / prompt craft / diagrams
    Write-Host "`nFind additional skills any time with: npx skills@latest find <keywords>" -ForegroundColor Yellow
    Install-Skill "agent-skills-hub/agent-skills-hub" "prompt-engineering-patterns" $WorkspaceRoot
    Install-Skill "anthropics/skills" "frontend-design" $FrontendRepo
    Install-Skill "vercel-labs/agent-skills" "web-design-guidelines" $FrontendRepo

    # System-design skills: build only the architecture needed for this claims workbench.
    $SystemSkills = @(
        "requirements-scoping",
        "back-of-the-envelope",
        "system-design",
        "api-design",
        "service-decomposition",
        "data-storage",
        "caching",
        "blob-store",
        "messaging-streaming",
        "consistency-coordination",
        "resilience-failure",
        "observability",
        "distributed-logging",
        "scaling-evolution",
        "architecture-diagram"
    )
    foreach ($SkillName in $SystemSkills) {
        Install-Skill "proyecto26/system-design-skills" $SkillName $SpecsRepo
    }

    # Official Angular Agent Skills, installed into the frontend repository.
    Install-Skill "angular/skills" "angular-developer" $FrontendRepo
    Install-Skill "angular/skills" "angular-new-app" $FrontendRepo

    # Optional imagery skill: only useful for decorative/illustrative image assets.
    Write-Host "`nOptional: Unsplash Asset Images is not needed for the claims UI by default." -ForegroundColor Yellow
    $InstallUnsplash = Read-Host "Install optional unsplash-asset-images skill? (y/N)"
    if ($InstallUnsplash -eq "y") {
        Install-Skill "MengTo/Skills" "unsplash-asset-images" $FrontendRepo
    }
}

if (-not $SkipGraphify) {
    if (Get-Command uv -ErrorAction SilentlyContinue) {
        Invoke-Checked "uv" @("tool", "install", "--upgrade", "graphifyy")
        Push-Location $WorkspaceRoot
        try {
            Invoke-Checked "graphify" @("install", "--project", "--platform", "codex")
        }
        finally {
            Pop-Location
        }
    }
    else {
        Write-Warning "uv not found. Install uv (for example: winget install astral-sh.uv), then run: uv tool install graphifyy; graphify install --project --platform codex"
    }
}

if (-not $SkipImpeccable) {
    Push-Location $WorkspaceRoot
    try {
        Invoke-Checked "npx" @("impeccable", "install")
    }
    finally {
        Pop-Location
    }
}

if (-not $SkipMattPocock) {
    Write-Host "`nInstalling relevant Matt Pocock engineering skills into each owning repository." -ForegroundColor Yellow
    $BackendRepo = Join-Path $WorkspaceRoot "protectyou-claims-workbench-backend"
    $MattTargets = @(
        @{ Path = $SpecsRepo; Skills = @("setup-matt-pocock-skills", "grill-with-docs", "to-spec", "to-tickets", "domain-modeling", "research") },
        @{ Path = $FrontendRepo; Skills = @("setup-matt-pocock-skills", "implement-spec", "tdd", "codebase-design", "code-review", "diagnosing-bugs", "pr") },
        @{ Path = $BackendRepo; Skills = @("setup-matt-pocock-skills", "implement-spec", "tdd", "domain-modeling", "codebase-design", "code-review", "diagnosing-bugs", "pr") }
    )
    foreach ($Target in $MattTargets) {
        foreach ($SkillName in $Target.Skills) {
            Install-Skill "mattpocock/skills" $SkillName $Target.Path
        }
    }
    Write-Host "Run /setup-matt-pocock-skills once in a repo only if you choose to configure its issue-tracker workflow." -ForegroundColor Yellow
}

if (-not $SkipDiagramPlugin) {
    if (Get-Command codex -ErrorAction SilentlyContinue) {
        Invoke-Checked "codex" @("plugin", "marketplace", "add", "cathrynlavery/diagram-design")
        Invoke-Checked "codex" @("plugin", "add", "diagram-design@diagram-design")
    }
    else {
        Write-Warning "Codex CLI not found. Later run: codex plugin marketplace add cathrynlavery/diagram-design; codex plugin add diagram-design@diagram-design"
    }
    Write-Host "Superpowers Codex CLI setup: run /plugins, search superpowers, choose Install Plugin." -ForegroundColor Yellow
}

Write-Host "`nSkill installation routine finished. Start a NEW Codex session to load changed skills." -ForegroundColor Green
Write-Host "Build the Graphify knowledge graph after implementation code is added; the documentation graph can be generated now with: graphify ." -ForegroundColor Green
