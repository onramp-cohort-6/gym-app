import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

class AppNavItem {
  const AppNavItem({
    required this.icon,
    required this.label,
    this.badgeCount = 0,
    this.isHighlighted = false,
  });

  final IconData icon;
  final String label;

  /// Unread items. 0 hides the badge.
  final int badgeCount;

  /// Puts the icon on a brand-colored square, for the main action.
  final bool isHighlighted;
}

/// The bottom navigation bar. Used once, by the app shell.
class AppBottomNav extends StatelessWidget {
  const AppBottomNav({
    required this.items,
    required this.selectedIndex,
    required this.onSelected,
    super.key,
  });

  final List<AppNavItem> items;
  final int selectedIndex;
  final ValueChanged<int> onSelected;

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: const BoxDecoration(
        border: Border(top: BorderSide(color: AppColors.border)),
      ),
      child: NavigationBar(
        selectedIndex: selectedIndex,
        onDestinationSelected: onSelected,
        destinations: [
          for (final item in items)
            NavigationDestination(
              icon: _NavIcon(item),
              selectedIcon: _NavIcon(item, isSelected: true),
              label: item.label,
            ),
        ],
      ),
    );
  }
}

class _NavIcon extends StatelessWidget {
  const _NavIcon(this.item, {this.isSelected = false});

  final AppNavItem item;
  final bool isSelected;

  @override
  Widget build(BuildContext context) {
    if (item.isHighlighted) {
      return Container(
        padding: const EdgeInsetsDirectional.all(5),
        decoration: const BoxDecoration(
          color: AppColors.primary,
          borderRadius: AppRadii.md,
        ),
        child: Icon(item.icon, color: AppColors.onPrimary),
      );
    }
    return Badge.count(
      count: item.badgeCount,
      isLabelVisible: item.badgeCount > 0,
      backgroundColor: AppColors.primary,
      textColor: AppColors.onPrimary,
      child: Icon(item.icon, fill: isSelected ? 1 : 0),
    );
  }
}
