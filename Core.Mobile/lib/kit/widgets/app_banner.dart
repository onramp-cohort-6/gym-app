import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:gymhive/kit/widgets/app_status_badge.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// A message that stays on the page, like a failed sign-in or a club rule.
/// For a short result of an action use `showAppSnackBar` instead.
class AppBanner extends StatelessWidget {
  const AppBanner({
    required this.message,
    this.status = AppStatus.accent,
    this.actionLabel,
    this.onAction,
    this.onDismiss,
    super.key,
  });

  final String message;

  /// `accent` is information. `neutral` looks the same.
  final AppStatus status;
  final String? actionLabel;
  final VoidCallback? onAction;

  /// Shows a close button. The caller removes the banner.
  final VoidCallback? onDismiss;

  @override
  Widget build(BuildContext context) {
    final (icon, color, border) = switch (status) {
      AppStatus.success => (
        Symbols.check_circle,
        AppColors.successForeground,
        AppColors.success,
      ),
      AppStatus.warning => (
        Symbols.warning,
        AppColors.warningForeground,
        AppColors.warning,
      ),
      AppStatus.error => (
        Symbols.error,
        AppColors.errorForeground,
        AppColors.error,
      ),
      _ => (Symbols.info, AppColors.accent, AppColors.border),
    };
    final textTheme = Theme.of(context).textTheme;

    return Semantics(
      liveRegion: true,
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: AppColors.surface,
          borderRadius: AppRadii.lg,
          border: Border.all(color: border),
        ),
        child: Padding(
          padding: const EdgeInsetsDirectional.fromSTEB(
            AppSpacing.md,
            AppSpacing.xs,
            AppSpacing.xs,
            AppSpacing.xs,
          ),
          child: Row(
            spacing: AppSpacing.sm,
            children: [
              Icon(icon, color: color),
              Expanded(
                child: Padding(
                  padding: const EdgeInsetsDirectional.symmetric(
                    vertical: AppSpacing.sm,
                  ),
                  child: Text(message, style: textTheme.bodySmall),
                ),
              ),
              if (actionLabel != null && onAction != null)
                Flexible(
                  flex: 0,
                  child: TextButton(
                    onPressed: onAction,
                    style: TextButton.styleFrom(
                      foregroundColor: AppColors.onPrimaryTint,
                      minimumSize: const Size(
                        AppSizes.touchTarget,
                        AppSizes.touchTarget,
                      ),
                      textStyle: textTheme.labelMedium,
                    ),
                    child: Text(actionLabel!),
                  ),
                ),
              if (onDismiss != null)
                IconButton(
                  icon: const Icon(Symbols.close, size: AppSizes.icon),
                  color: AppColors.onSurfaceVariant,
                  tooltip: AppLocalizations.of(context).dismiss,
                  onPressed: onDismiss,
                ),
            ],
          ),
        ),
      ),
    );
  }
}
