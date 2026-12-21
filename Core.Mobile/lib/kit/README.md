# UI kit

Import one file: `package:gymhive/kit/kit.dart`. See every widget live with the gallery: run a debug build and press
the widgets icon in the top bar of a placeholder screen. The gallery can switch language and text size.

| Need | Use |
|---|---|
| Main, secondary or destructive action, or an inline link | `AppButton` with `variant` (`link` is plain accent text; use `expand: false`); `isLoading` while it runs |
| Icon-only action | `AppIconButton` (its `label` is required) |
| Text or password input | `AppTextField`; `validator` in a `Form`, or `errorText` |
| Grouped content | `AppCard`; `onTap` makes all of it a button |
| Row in a list or in settings | `AppListTile` |
| Person | `AppAvatar` |
| Status of a booking, request or order | `AppStatusBadge` with `AppStatus` |
| Filters above a list | `AppFilterChip` |
| Two to four views on one page | `AppTabs` |
| Page title and actions | `AppTopBar` |
| Short task over the page | `showAppSheet` |
| Confirm before acting | `showAppConfirmDialog` |
| Result of an action | `showAppSnackBar` |
| Loading, empty, error, offline, no access, not built | `AppStateView.loading`, `.empty`, `.error`, `.offline`, `.permissionDenied`, `.comingSoon`; `isCompact: true` for a one-line row inside a page |
| A small busy indicator in a row or a field | `AppSpinner` |
| Content still loading, in its own shape | `AppSkeletonCard`, `AppSkeletonListTile`, or `AppSkeleton` blocks |
| A message that stays on the page | `AppBanner` with `AppStatus`, optional action and dismiss |
| Top bar of a main tab | `AppGymHeader` (gym name and logo, switcher, search, notifications) |

`AppBottomNav` is used once, by the app shell. Give `AppGymHeader` only the callbacks that work: a missing one hides its button.

## Example

A list loaded by a Riverpod provider:

```dart
Scaffold(
  appBar: AppTopBar(title: l10n.bookingsTitle),
  body: switch (ref.watch(bookingsProvider)) {
    AsyncData(:final value) when value.isEmpty => AppStateView.empty(
      title: l10n.bookingsEmpty,
    ),
    AsyncData(:final value) => BookingList(bookings: value),
    AsyncError() => AppStateView.error(
      onRetry: () => ref.invalidate(bookingsProvider),
    ),
    _ => const AppStateView.loading(),
  },
)
```

## Changing the kit

- Add a widget only when a second feature needs it. Until then it stays in its feature.
- Add it to `kit.dart`, the gallery, this table and `test/kit_test.dart`, in its own small pull request.
- Check it in the gallery in both languages and with large text.
- Icons come from `Symbols` (`material_symbols_icons`), in the outlined style without a suffix. Arrows and other
  directional icons mirror in Arabic by themselves.
