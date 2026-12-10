import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

/// A square button with only an icon. [label] is read by screen readers and
/// shown on long press.
class AppIconButton extends StatelessWidget {
  const AppIconButton({
    required this.icon,
    required this.label,
    required this.onPressed,
    this.isFilled = false,
    super.key,
  });

  final IconData icon;
  final String label;
  final VoidCallback? onPressed;

  /// Adds a background and border, for a button that stands on its own.
  final bool isFilled;

  @override
  Widget build(BuildContext context) {
    return IconButton(
      icon: Icon(icon),
      tooltip: label,
      onPressed: onPressed,
      style: IconButton.styleFrom(
        foregroundColor: AppColors.onSurface,
        disabledForegroundColor: AppColors.outline,
        backgroundColor: isFilled ? AppColors.surfaceElevated : null,
        fixedSize: const Size.square(AppSizes.touchTarget),
        shape: RoundedRectangleBorder(
          borderRadius: AppRadii.md,
          side: isFilled
              ? const BorderSide(color: AppColors.border)
              : BorderSide.none,
        ),
      ),
    );
  }
}
