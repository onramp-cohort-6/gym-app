import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

enum AppStatus { neutral, accent, success, warning, error }

/// A small status label. The text carries the meaning, the color supports it.
class AppStatusBadge extends StatelessWidget {
  const AppStatusBadge({
    required this.label,
    this.status = AppStatus.neutral,
    this.icon,
    super.key,
  });

  final String label;
  final AppStatus status;
  final IconData? icon;

  @override
  Widget build(BuildContext context) {
    final (background, foreground) = switch (status) {
      AppStatus.neutral => (
        AppColors.surfaceElevated,
        AppColors.onSurfaceVariant,
      ),
      AppStatus.accent => (AppColors.primaryTint, AppColors.onPrimaryTint),
      AppStatus.success => (
        AppColors.surfaceElevated,
        AppColors.successForeground,
      ),
      AppStatus.warning => (
        AppColors.surfaceElevated,
        AppColors.warningForeground,
      ),
      AppStatus.error => (AppColors.surfaceElevated, AppColors.errorForeground),
    };
    return DecoratedBox(
      decoration: BoxDecoration(color: background, borderRadius: AppRadii.sm),
      child: Padding(
        padding: const EdgeInsetsDirectional.symmetric(
          horizontal: AppSpacing.sm,
          vertical: AppSpacing.xs,
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          spacing: AppSpacing.xs,
          children: [
            if (icon != null)
              Icon(icon, size: AppSizes.iconSm, color: foreground),
            Flexible(
              child: Text(
                label,
                style: Theme.of(context).textTheme.labelSmall!
                    .copyWith(color: foreground),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
