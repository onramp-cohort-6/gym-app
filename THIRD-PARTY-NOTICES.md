# Third-party notices

The MIT license in [LICENSE](LICENSE) covers only the original code and documentation in this
repository. Everything listed here keeps its own license. Package licenses below were read from each
package's own metadata (`.nuspec` or `package.json` / bundled license file); check the package itself
for the authoritative text.

## Not covered by the MIT grant

| Path | What it is | Terms |
|---|---|---|
| `Core.Client/src/kit/` | UI component kit used by the React client | Third-party. Derived from a commercially licensed UI template and heavily modified; its original license terms apply and it is not covered by the MIT grant. |
| `Core.Client/public/img/` | Images (avatars, illustrations, flags, logos) | Third-party. Derived from a commercially licensed UI template and heavily modified; its original license terms apply and it is not covered by the MIT grant. |

## Dependencies that need attention

### Hangfire (LGPL-3.0, used unmodified)

- Packages: `Hangfire.Core`, `Hangfire.AspNetCore`, `Hangfire.PostgreSql` (NuGet).
- Hangfire is multi-licensed: GNU LGPL v3, or a paid commercial license from Hangfire OÜ.
  `Hangfire.PostgreSql` is licensed under the LGPL v3.
- This repository uses the published packages as-is, unmodified, referenced as NuGet dependencies.
  If you modify Hangfire itself or redistribute it, the LGPL v3 obligations apply (or buy the
  commercial license).
- Project: https://www.hangfire.io and https://github.com/frankhommers/Hangfire.PostgreSql

### ApexCharts (revenue-gated license)

- Packages: `apexcharts`, `react-apexcharts` (npm, used by the UI kit's chart component).
- Dual license. The free Community License is only for individuals, non-profits, educators and
  organisations with **less than USD 2 million in annual revenue**; organisations at or above that
  must buy a commercial license. Read the `LICENSE` file shipped in each package before use.
- If you build a product on this starter, check that your organisation qualifies, or replace the
  chart library.
- Project: https://apexcharts.com

## Other notable components

| Component | Where | License |
|---|---|---|
| Npgsql, Npgsql.EntityFrameworkCore.PostgreSQL | NuGet (backend data access) | PostgreSQL License |
| Inter font | Loaded at runtime from Google Fonts (`Core.Client/src/assets/styles/app.css`); not bundled | SIL Open Font License 1.1 |
| Barlow Condensed, Inter and IBM Plex Sans Arabic fonts | Bundled with the mobile app (`Core.Mobile/assets/fonts/`) | SIL Open Font License 1.1 (full text next to the fonts) |
| Material Symbols icons (`material_symbols_icons`) | pub.dev package used by the mobile app | Apache-2.0 |
| `security-audit` Claude skill | `.claude/skills/security-audit/` and `Core.Client/.claude/skills/security-audit/` | MIT, Copyright (c) 2025-2026 Cloudflare, Inc. (full text in each folder's `LICENSE`) |

## Everything else

The remaining NuGet and npm dependencies are under permissive licenses (mostly MIT and Apache-2.0,
plus ISC and BSD variants). Some build- and lint-only npm packages use MPL-2.0, CC-BY-4.0 or similar;
they are not shipped in the built app. See each package's metadata for its exact license.
