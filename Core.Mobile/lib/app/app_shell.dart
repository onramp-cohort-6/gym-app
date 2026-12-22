import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/staff_shortcuts_provider.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The frame around the five main tabs: the current page and the bottom bar.
class AppShell extends ConsumerWidget {
  const AppShell({required this.shell, super.key});

  final StatefulNavigationShell shell;

  /// Position of Profile in the bottom bar and the router's branches.
  static const _profileTab = 4;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    // Android back inside a tab pops that tab's own pages first (the branch
    // navigator handles it). Only when the tab is at its first page does back
    // reach this scope: on Home it exits the app, on any other tab it goes to
    // Home.
    return PopScope(
      canPop: shell.currentIndex == 0,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) shell.goBranch(0);
      },
      child: Scaffold(
        body: shell,
        bottomNavigationBar: AppBottomNav(
          selectedIndex: shell.currentIndex,
          // Tapping the open tab again returns to its first page.
          onSelected: (index) {
            // Tabs stay alive, so opening Profile reads the staff counts again
            // (and retries a failed load, which hides the entry).
            if (index == _profileTab) ref.invalidate(staffShortcutsProvider);
            shell.goBranch(index, initialLocation: index == shell.currentIndex);
          },
          items: [
            AppNavItem(icon: Symbols.home, label: l10n.navHome),
            AppNavItem(icon: Symbols.explore, label: l10n.navExplore),
            AppNavItem(
              icon: Symbols.qr_code_scanner,
              label: l10n.navCheckIn,
              isHighlighted: true,
            ),
            AppNavItem(
              icon: Symbols.chat_bubble,
              label: l10n.navChats,
              badgeCount: ref.watch(totalUnreadProvider),
            ),
            AppNavItem(icon: Symbols.person, label: l10n.navProfile),
          ],
        ),
      ),
    );
  }
}
