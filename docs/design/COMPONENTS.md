# Shared Flutter kit

The kit (`Core.Mobile/lib/kit/`) holds about 15 small building blocks. Everything else stays in its feature.
IDs are the screen numbers in [SCREEN_MAP.md](SCREEN_MAP.md).

## In the kit

| Component | Use | References |
|---|---|---|
| Button | Primary, secondary and destructive actions, with a loading state | 07-10, 54, 57 |
| Icon button | Icon-only action with a required accessible label | 01, 12, 28 |
| Text field | Label, hint, error, password | 07-10, 49, 53 |
| Card | Surface with a hairline border, optionally tappable | 02, 05, 57 |
| List tile | Row with leading, title, subtitle, trailing | 04, 51, 53 |
| Avatar | Photo, or initials when there is none | 04, 24, 30 |
| Status badge | Neutral, accent, success, warning, error; always has text | 32, 37, 41 |
| Filter chip | Single filter in a row | 29, 34, 38 |
| Tabs | Switch between lists on one page | 24, 25, 32 |
| Top bar | Title, back, actions | 12, 21, 51 |
| Bottom navigation | Home, Explore, Check-in, Chats, Profile | 01-05 |
| Bottom sheet | Short tasks and choices | 11, 18, 31, 43 |
| Confirm dialog | Confirm an action, including destructive ones | 54, 57 |
| Snackbar | Short result message | 57 |
| State view | Loading, empty, error, offline, coming soon | 14, 20, 57 |

## Not in the kit

Feature widgets (post card, message bubble, booking card, leaderboard row, product card and so on) live in
`lib/features/<name>/`. Move one to the kit only when a second feature really needs it, in its own small pull request.

## Rules for kit components

- Style values come from the theme. No color, size or font literals.
- Touch targets are at least 48dp.
- Status is never shown by color alone.
- They work in English (left to right) and Arabic (right to left), and with large text.
- They take plain values and callbacks. No providers, no HTTP, no gym name or logo built in.
- 1 CSS px in the references is 1 Flutter logical pixel. `TextStyle.height` is line height divided by font size.
