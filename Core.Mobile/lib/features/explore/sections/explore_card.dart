import 'package:go_router/go_router.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One feature on the Explore hub. Opens [route] over the tab, so back
/// returns to Explore.
class ExploreCard extends StatelessWidget {
  const ExploreCard({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.route,
    super.key,
  });

  final IconData icon;
  final String title;
  final String subtitle;
  final String route;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return AppCard(
      onTap: () => context.push(route),
      child: Row(
        children: [
          Icon(icon, color: AppColors.accent, size: AppSizes.iconLg),
          const SizedBox(width: AppSpacing.lg),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title, style: textTheme.titleMedium),
                Text(subtitle, style: textTheme.bodySmall),
              ],
            ),
          ),
          const Icon(Symbols.chevron_right),
        ],
      ),
    );
  }
}
