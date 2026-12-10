import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

/// One filter in a row of filters.
class AppFilterChip extends StatelessWidget {
  const AppFilterChip({
    required this.label,
    required this.isSelected,
    required this.onSelected,
    super.key,
  });

  final String label;
  final bool isSelected;
  final ValueChanged<bool>? onSelected;

  @override
  Widget build(BuildContext context) {
    return FilterChip(
      label: Text(label),
      selected: isSelected,
      onSelected: onSelected,
      materialTapTargetSize: MaterialTapTargetSize.padded,
      backgroundColor: AppColors.surface,
      selectedColor: AppColors.primaryTint,
      checkmarkColor: AppColors.onPrimaryTint,
      labelStyle: Theme.of(context).textTheme.labelMedium!.copyWith(
        color: isSelected
            ? AppColors.onPrimaryTint
            : AppColors.onSurfaceVariant,
      ),
      shape: const RoundedRectangleBorder(borderRadius: AppRadii.md),
      side: BorderSide(
        color: isSelected ? AppColors.accent : AppColors.outline,
      ),
    );
  }
}
