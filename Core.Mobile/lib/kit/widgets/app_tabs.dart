import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

/// Switches between two to four views on one page.
class AppTabs extends StatelessWidget {
  const AppTabs({
    required this.labels,
    required this.selectedIndex,
    required this.onSelected,
    super.key,
  }) : assert(labels.length > 1 && labels.length < 5);

  final List<String> labels;
  final int selectedIndex;
  final ValueChanged<int> onSelected;

  @override
  Widget build(BuildContext context) {
    final style = Theme.of(context).textTheme.labelMedium!;
    return Material(
      color: AppColors.surface,
      shape: const RoundedRectangleBorder(
        borderRadius: AppRadii.md,
        side: BorderSide(color: AppColors.border),
      ),
      child: Padding(
        padding: const EdgeInsetsDirectional.all(AppSpacing.xs),
        child: Row(
          children: [
            for (final (index, label) in labels.indexed)
              Expanded(
                child: Semantics(
                  button: true,
                  selected: index == selectedIndex,
                  inMutuallyExclusiveGroup: true,
                  child: InkWell(
                    onTap: () => onSelected(index),
                    borderRadius: AppRadii.sm,
                    child: AnimatedContainer(
                      duration: AppMotion.stateChange,
                      curve: AppMotion.stateChangeCurve,
                      alignment: Alignment.center,
                      constraints: const BoxConstraints(
                        minHeight: AppSizes.touchTarget,
                      ),
                      padding: const EdgeInsetsDirectional.symmetric(
                        horizontal: AppSpacing.sm,
                      ),
                      decoration: BoxDecoration(
                        color: index == selectedIndex
                            ? AppColors.surfaceElevated
                            : null,
                        borderRadius: AppRadii.sm,
                      ),
                      child: Text(
                        label,
                        textAlign: TextAlign.center,
                        style: style.copyWith(
                          color: index == selectedIndex
                              ? AppColors.onSurface
                              : AppColors.onSurfaceVariant,
                        ),
                      ),
                    ),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
