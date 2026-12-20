import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:gymhive/kit/widgets/app_spinner.dart';
import 'package:material_ui/material_ui.dart';

enum AppButtonVariant { primary, secondary, destructive, link }

/// A text button, full width by default. A null [onPressed] disables it.
///
/// [AppButtonVariant.link] is plain accent text with no fill or border, for an
/// inline action such as "Forgot password?". Pass `expand: false` to keep it
/// the width of its label.
class AppButton extends StatelessWidget {
  const AppButton({
    required this.label,
    required this.onPressed,
    this.variant = AppButtonVariant.primary,
    this.icon,
    this.isLoading = false,
    this.expand = true,
    super.key,
  });

  final String label;
  final VoidCallback? onPressed;
  final AppButtonVariant variant;
  final IconData? icon;

  /// Shows a spinner and ignores taps. The label stays readable.
  final bool isLoading;
  final bool expand;

  @override
  Widget build(BuildContext context) {
    final (background, foreground) = switch (variant) {
      AppButtonVariant.primary => (AppColors.primary, AppColors.onPrimary),
      AppButtonVariant.secondary => (
        AppColors.surfaceElevated,
        AppColors.onSurface,
      ),
      AppButtonVariant.destructive => (AppColors.error, AppColors.onError),
      AppButtonVariant.link => (Colors.transparent, AppColors.accent),
    };
    final hasBorder =
        onPressed == null || isLoading || variant == AppButtonVariant.secondary;

    final isLink = variant == AppButtonVariant.link;
    return FilledButton(
      onPressed: isLoading ? null : onPressed,
      style: FilledButton.styleFrom(
        backgroundColor: background,
        foregroundColor: foreground,
        disabledBackgroundColor: isLink
            ? Colors.transparent
            : AppColors.surfaceElevated,
        disabledForegroundColor: AppColors.onSurfaceVariant,
        textStyle: Theme.of(context).textTheme.labelLarge,
        minimumSize: Size(
          expand ? double.infinity : AppSizes.touchTarget,
          AppSizes.touchTarget,
        ),
        padding: const EdgeInsetsDirectional.symmetric(
          horizontal: AppSpacing.lg,
          vertical: AppSpacing.md,
        ),
        shape: const RoundedRectangleBorder(borderRadius: AppRadii.md),
        side: hasBorder && !isLink
            ? const BorderSide(color: AppColors.border)
            : null,
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        mainAxisAlignment: MainAxisAlignment.center,
        spacing: AppSpacing.sm,
        children: [
          if (isLoading)
            const AppSpinner()
          else if (icon != null)
            Icon(icon, size: AppSizes.icon),
          Flexible(child: Text(label, textAlign: TextAlign.center)),
        ],
      ),
    );
  }
}
