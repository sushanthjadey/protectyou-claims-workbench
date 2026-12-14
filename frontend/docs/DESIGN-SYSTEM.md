# Claims Workbench design system

The visual language uses a quiet slate canvas, a deep navy navigation rail, white work surfaces, and restrained blue actions and links. It favors clear hierarchy, compact operational density, visible keyboard focus, and predictable spacing over decorative dashboard patterns.

## Foundations

Global CSS custom properties in `src/styles.scss` define semantic colors, radii, shadows, and content width. The current primary action/link color is `--color-action` (`#075bcc`) and the navigation rail is `--color-sidebar` (`#06284b`); avoid replacing these approved navy/blue tokens with teal. Use the spacing rhythm in quarter-rem increments (4 px) and prefer 8, 12, 16, 24, and 32 px for layout. Breakpoints are 900 px for collapsed navigation and 560 px for compact page layouts.

Typography uses native system sans-serif fonts to avoid an external font request. Page headings are short and prominent; supporting text uses the muted text color. Never communicate status with color alone: status text remains visible.

## Components and patterns

Available components include breadcrumbs, page headers, alerts, status badges, loading, empty and error states, and a reusable icon. Global patterns define buttons, form controls, cards, tables, dialogs, and toast notifications. Use semantic elements and native dialog behavior when adding dialogs. Scrollable tables must be named keyboard-focusable regions; mobile navigation must not leave visually hidden links in the tab order. The global focus indicator uses a light inner outline and a primary outer ring so it remains visible against both the navy rail and light work surfaces. Keep feature styling scoped to its component.

## Accessibility

Use landmark elements, logical heading levels, labels tied to controls, `:focus-visible`, and reduced-motion handling. Decorative icons are hidden from assistive technology; meaningful icons need a text label. Responsive navigation exposes expanded state and a close action.

## Design critique

The shell keeps navigation limited to the currently implemented workbench route. It avoids invented claim metrics and sample records. Empty content is explicitly represented as a state, and local development identity is labeled as such.


## Financial presentation

Display reserve, paid and recovery as separate amounts, with the explicit currency code. Preserve the available fractional precision (up to the API's eight decimal places) in presentation; do not force a two-decimal display or infer a formula for outstanding liability. Missing fields are labelled **Not supplied**, and stale exposure is visibly flagged.
