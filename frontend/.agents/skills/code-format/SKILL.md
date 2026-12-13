---
name: code-format
description: Apply the formatter already selected by each project across this multi-language workspace. Use for C#, TypeScript/JavaScript, JSON, YAML, Markdown, and other source or configuration files when the owning project already defines a formatter.
---

# Workspace Code Formatting

Use only formatters and versions declared by the project owning the changed files. Do not install packages or impose new style rules as part of routine formatting.

## Workflow

1. Read the nearest `AGENTS.md`, project manifests, formatter configuration, and current Git status.
2. Classify the changed paths by owning project and language. Do not format another repository or project as a side effect.
3. For backend C# files, use the local CSharpier tool (`dotnet csharpier check .`; apply only with task authorization). CSharpier owns C# layout. Use `dotnet format style` only for SDK analyzer/style diagnostics, not overlapping whitespace formatting.
4. For TypeScript/JavaScript, JSON, YAML, Markdown, HTML, and CSS, use that project’s declared formatter and version. If no formatter is declared, report that formatting is not configured instead of introducing a new dependency.
5. Keep generated, vendored, and build-output files excluded unless project guidance explicitly includes them.
6. Inspect the diff after any mutating formatter. Re-run the corresponding check mode and the relevant build/tests.

## Report

State which formatter ran for each changed language, exact commands and results, any unformatted scope, and whether a formatter changed files.
