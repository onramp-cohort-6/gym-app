---
name: "GYMHIVE — Premium Athletic Dark Editorial"
description: "Multi-tenant mobile gym community design system built on deep charcoal slate surfaces, electric crimson accents, condensed display typography, and high-contrast athletic photography."
---

> **Corrections for this repository.** The text below is the original Google Stitch export; these points override it.
>
> - Only the five main tabs use the bottom navigation bar. Sign-in, full-screen viewers, detail pages and sheets may leave it out.
> - The `components/*.html` files named under "Components" were never exported. Use [COMPONENTS.md](COMPONENTS.md).
> - Arabic text uses IBM Plex Sans Arabic for every role, including display and headline, with no letter spacing.
> - The third tab is labelled "Check-in".
> - `accent-foreground` on `surface-elevated` has a contrast of 3.98:1. Use it for small text only on `background` and `surface`.
> - `outline` on `surface` has a contrast of 2.25:1, too faint for input borders. Use `on-surface-variant` there.

## Overview

GYMHIVE is a multi-tenant mobile gym community platform. Each fitness club operates its own branded community space—with its own gym name, club mark, member roster, challenges, and local feed—inside a unified, high-craft dark editorial interface.

The visual identity is **Premium Athletic Dark Editorial**: bold, confident, slightly industrial, and welcoming to both first-time lifters and seasoned athletes. It pairs deep charcoal slate surfaces with restrained electric crimson accents, condensed athletic display type, and dramatic high-contrast photography.

### Multi-Tenant Brand Rule

- **Platform vs. Club Identity:** GYMHIVE is the platform shell; the active gym (e.g., *Atlantis Gym*) is a dynamic tenant slot in the header switcher and club-specific surfaces.
- **No Hardcoded Gym Branding:** Reusable components (buttons, cards, navigation bars, message rows, badges) must never hardcode a specific gym's name, colors, or logo.

### Do's and Don'ts

- **Do** use deep charcoal slate (`#191F28`, `#222A35`, `#2C3542`) for background and tonal surface hierarchy.
- **Do** reserve electric crimson (`#EA0142`) for primary actions, active navigation states, key challenge highlights, and subtle lighting accents.
- **Do** use `#FFFFFF` on `#EA0142` primary buttons, and `#FF527B` for small accent labels on dark surfaces.
- **Do** use moderately rounded corners (`8px`–`12px`) for cards, inputs, and buttons.
- **Don't** use pure `#000000` backgrounds, glassmorphism (`backdrop-blur`), neon glow blobs, or excessive gradients.
- **Don't** introduce competing brand colors (no lime green, purple, or cyan); reserve green/amber/red strictly for semantic success, warning, and error states.
- **Don't** use pill-shaped (`rounded-full`) buttons or cards; reserve `rounded-full` for user avatars and small status dots.

## Colors

The palette anchors on deep charcoal slate rather than pure black, creating a disciplined dark canvas where athletic photography and electric crimson accents carry immediate authority.

- **Background & Surfaces:** `#191F28` main canvas, `#222A35` primary card surface, and `#2C3542` elevated surface (modals, active states, sticky bars).
- **Electric Crimson Accent:** `#EA0142` for primary CTAs, active tabs, and brand highlights; `#FF527B` for small accent text on dark backgrounds; `#40000B` for subtle crimson-tinted containers.
- **Text & Borders:** `#FFFFFF` primary text, `#A5AFBD` secondary metadata text, and `#343D49` crisp hairline dividers.
- **Semantic States:** Used strictly for check-in verification, streaks, warnings, and errors—never decoratively.

```yaml
colors:
  background: "#191F28"
  on-background: "#FFFFFF"
  surface: "#222A35"
  on-surface: "#FFFFFF"
  on-surface-variant: "#A5AFBD"
  surface-elevated: "#2C3542"
  on-surface-elevated: "#FFFFFF"
  primary: "#EA0142"
  on-primary: "#FFFFFF"
  accent-foreground: "#FF527B"
  primary-tint: "#40000B"
  on-primary-tint: "#FFDADA"
  border: "#343D49"
  outline: "#595F69"
  success: "#15803D"
  on-success: "#FFFFFF"
  success-foreground: "#4ADE80"
  warning: "#B45309"
  on-warning: "#FFFFFF"
  warning-foreground: "#FBBF24"
  error: "#BA1A1A"
  on-error: "#FFFFFF"
  error-foreground: "#FF897D"
```

## Typography

A disciplined three-family system balances editorial punch with everyday mobile legibility and future RTL readiness:

- **Barlow Condensed** (`display`, `headline`): Bold, uppercase-friendly condensed display type for screen titles, challenge banners, leaderboard ranks, and achievement callouts.
- **Inter** (`title`, `body`, `label`): Clean, high-x-height UI sans-serif for navigation, social posts, chat threads, forms, and buttons.
- **IBM Plex Sans Arabic** (`arabic`): Companion typeface for bilingual Arabic / RTL content support.

```yaml
typography:
  display-lg:
    fontFamily: "Barlow Condensed"
    fontSize: 44px
    fontWeight: 800
    lineHeight: 48px
    letterSpacing: -0.5px
  display-lg-mobile:
    fontFamily: "Barlow Condensed"
    fontSize: 32px
    fontWeight: 800
    lineHeight: 36px
    letterSpacing: -0.25px
  headline-lg:
    fontFamily: "Barlow Condensed"
    fontSize: 36px
    fontWeight: 700
    lineHeight: 40px
    letterSpacing: 0px
  headline-lg-mobile:
    fontFamily: "Barlow Condensed"
    fontSize: 28px
    fontWeight: 700
    lineHeight: 32px
    letterSpacing: 0px
  headline-md:
    fontFamily: "Barlow Condensed"
    fontSize: 24px
    fontWeight: 700
    lineHeight: 28px
    letterSpacing: 0.2px
  headline-sm:
    fontFamily: "Barlow Condensed"
    fontSize: 20px
    fontWeight: 700
    lineHeight: 24px
    letterSpacing: 0.3px
  title-lg:
    fontFamily: "Inter"
    fontSize: 18px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: -0.1px
  title-md:
    fontFamily: "Inter"
    fontSize: 15px
    fontWeight: 600
    lineHeight: 20px
    letterSpacing: 0px
  body-lg:
    fontFamily: "Inter"
    fontSize: 15px
    fontWeight: 400
    lineHeight: 22px
    letterSpacing: 0px
  body-md:
    fontFamily: "Inter"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 20px
    letterSpacing: 0px
  body-sm:
    fontFamily: "Inter"
    fontSize: 12px
    fontWeight: 400
    lineHeight: 16px
    letterSpacing: 0.1px
  label-lg:
    fontFamily: "Inter"
    fontSize: 14px
    fontWeight: 600
    lineHeight: 18px
    letterSpacing: 0.2px
  label-md:
    fontFamily: "Inter"
    fontSize: 12px
    fontWeight: 600
    lineHeight: 16px
    letterSpacing: 0.3px
  label-sm:
    fontFamily: "Inter"
    fontSize: 11px
    fontWeight: 600
    lineHeight: 14px
    letterSpacing: 0.4px
  arabic-md:
    fontFamily: "IBM Plex Sans Arabic"
    fontSize: 15px
    fontWeight: 500
    lineHeight: 22px
    letterSpacing: 0px
```

## Layout & Spacing

Mobile-first **Fluid Grid** on a strict `4px` / `8px` base rhythm (`16px` horizontal screen padding, `12px`–`16px` card internal padding, `20px`–`24px` section separation). Every screen respects a fixed top app bar and a 5-item bottom navigation bar (`Home`, `Explore`, `Check-In`, `Chats`, `Profile`) with matching bottom scroll clearance.

```yaml
spacing:
  gutter-xs: 4px
  gutter-sm: 8px
  gutter-md: 12px
  gutter-lg: 16px
  gutter-xl: 24px
  section: 28px
  page-margin: 16px
```

## Elevation & Depth

Hierarchy is built through **tonal surface stepping** (`#191F28` → `#222A35` → `#2C3542`) paired with crisp `1px` structural borders (`#343D49`). No drop-shadow clutter, no backdrop blur, and no translucent glassmorphism.

## Shapes

Moderately rounded, athletic-industrial geometry. Rectangular cards, inputs, and buttons use `8px`–`12px` radii; pills are avoided on interactive controls.

```yaml
rounded:
  sm: 4px
  DEFAULT: 8px
  md: 10px
  lg: 12px
  xl: 16px
  full: 9999px
```

## Motion & Micro-interaction

Fast, crisp, mechanical feedback. Interactive presses and tab switches settle in `120ms`; drawers and sheets enter smoothly with deceleration in `220ms`. Nothing loops decoratively.

```yaml
motion:
  state-change:
    duration: 120ms
    delay: 0ms
    timingFunction: ease-out
  surface-enter:
    duration: 220ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0, 0, 1)
  surface-exit:
    duration: 150ms
    delay: 0ms
    timingFunction: cubic-bezier(0.3, 0, 1, 1)
```

## Voice & Content Strategy

- **Tone:** Direct, athletic, encouraging, zero fluff. Speaks to both a beginner booking their first mobility class and a veteran chasing a deadlift PR.
- **Capitalisation:** Condensed display headings and section banners use uppercase or strong title case; body copy, chat messages, and form labels use sentence case.
- **Action Labels:** Specific verbs (`Book Class`, `Check In`, `Join Challenge`, `Switch Gym`)—never generic `OK` or `Submit`.
- **Numbers:** Tabular numerals (`tabular-nums`) for points, streaks, class times, and leaderboard ranks.

## Components

Component implementations live as individual HTML sticker sheet files in
`components/`. Each file contains the canonical, styled HTML components with
`<!-- COMPONENT: name -->` comment markers. Read each file before use.

- **Avatar** → `@components/avatar.html` — `avatar-image`, `avatar-editable`
- **Badge** → `@components/badge.html` — `badge-numeric`, `badge-dot`
- **Button** → `@components/button.html` — `button-primary`, `button-icon`, `button-with-icon`
- **Card** → `@components/card.html` — `card-elevated`, `card-action`, `card-interactive`, `card-interactive-2`
- **Tabs** → `@components/tabs.html` — `tabs-horizontal`, `tabs-with-icon`
