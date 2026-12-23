import 'package:gymhive/kit/kit.dart';
import 'package:material_ui/material_ui.dart';

/// A label with an optional second line and badge, and its value at the end.
class MembershipRow extends StatelessWidget {
  const MembershipRow({
    required this.label,
    required this.value,
    this.detail,
    this.badge,
    super.key,
  });

  final String label;
  final String value;
  final String? detail;
  final Widget? badge;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return MergeSemantics(
      child: Row(
        spacing: AppSpacing.md,
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.xs,
              children: [
                Text(label, style: textTheme.bodyMedium),
                if (detail case final detail?)
                  Text(
                    detail,
                    style: textTheme.bodySmall!.copyWith(
                      color: AppColors.onSurfaceVariant,
                    ),
                  ),
                ?badge,
              ],
            ),
          ),
          Expanded(
            child: Text(
              value,
              textAlign: TextAlign.end,
              style: textTheme.labelLarge!.tabular,
            ),
          ),
        ],
      ),
    );
  }
}
