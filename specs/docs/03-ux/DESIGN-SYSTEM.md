# Design System Specification

**Status:** The visual direction was approved by the user on 2026-12-14. Exact token values remain provisional and require rendered visual verification.

## Principles
- Consistency over novelty.
- Readability over visual density.
- Status uses text + icon/shape + colour, never colour alone.
- Shared components must encode accessibility and interaction states.
- No arbitrary one-off spacing, shadows or typography.

## Approved visual direction
- Deep navy primary navigation with a light neutral workspace.
- Blue primary actions and links; restrained, labelled status tokens.
- Compact metric cards, bordered panels and scannable data tables with generous alignment.
- Use the existing ProtectYou product name without Chubb logos or other unapproved brand assets.
- Keep synthetic examples explicitly labelled and avoid copying screenshot values as factual claims.

## Token categories to define before implementation

- `color.surface.*`
- `color.text.*`
- `color.border.*`
- `color.action.*`
- `color.status.*`
- `space.1` through `space.8`
- `radius.sm`, `radius.md`, `radius.lg`
- `font.family`, `font.size.*`, `font.weight.*`, `lineHeight.*`
- `shadow.*`
- `zIndex.*`

## Required component patterns
- App shell / primary navigation
- Page header and breadcrumbs
- Data table / responsive claim list
- Search and filter controls
- Status badge
- Exposure summary card
- Timeline / event list
- Document list and uploader
- Communication history/form
- Confirmation dialog
- Toast/inline alert
- Skeleton, empty, no-results and error states
- Form field with label, hint and error

## Interaction states
Every interactive component must define default, hover, focus-visible, active, disabled, loading and error states as applicable.

## Review checklist
- Does the layout prioritize the adjuster's next decision?
- Are dense data values scannable?
- Are currency, date and timezone conventions explicit?
- Is focus order logical?
- Are contrast and non-colour indicators sufficient?
- Are loading, empty, stale and failure states designed?
