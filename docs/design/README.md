# GYMHIVE mobile design references

Visual references for the member app (`Core.Mobile/`): 57 screens exported from Google Stitch as HTML, plus
the notes needed to build them in Flutter. Nothing here is production code and nothing here is built or served.

## How to use it

1. Find the screen in [SCREEN_MAP.md](SCREEN_MAP.md) and open only that `screens/<name>/code.html`.
2. Check [IMPLEMENTATION_NOTES.md](IMPLEMENTATION_NOTES.md) for the known mistakes in that mockup.
3. Build it with the shared Flutter kit ([COMPONENTS.md](COMPONENTS.md)), not by translating the HTML or Tailwind classes.
4. List intentional differences from the reference in the pull request.

## What wins when sources disagree

1. The API and the rules in the root `CLAUDE.md`.
2. The data model in [docs/gym/er-diagrams.md](../gym/er-diagrams.md).
3. `IMPLEMENTATION_NOTES.md`.
4. The mockups. They decide how a screen looks, never what the product does. A mockup does not put a feature in V1.

## Contents

| File | What it is |
|---|---|
| `screens/` | The 57 original HTML exports, unchanged. Do not edit them. |
| `index.html` | Links to every screen. Open it in a browser. |
| `DESIGN.md` | The Stitch design system: colors, type, spacing, shapes, motion, voice. One corrections note was added. |
| `tokens.json` | The same values as JSON. |
| `SCREEN_MAP.md` | Every screen with its purpose and related screens. |
| `COMPONENTS.md` | What belongs in the shared kit and what stays in a feature. |
| `IMPLEMENTATION_NOTES.md` | Corrections and open questions per screen. |

## Limits

- The screens load Tailwind, Google Fonts and photos from the internet. The photo links returned 403 when tested
  on 2026-12-10, so expect empty image areas.
- Links inside the screens do not work. Use `index.html`.
- All people, gyms, prices, dates and scores are invented sample data.

## Origin and license

The screens were generated with Google Stitch. The Google Terms of Service (effective 2026-07-30,
<https://policies.google.com/terms>) say Google will not claim ownership of original content generated with its
services. The photos are linked, not copied into this repository. No fonts or icons are included here.
