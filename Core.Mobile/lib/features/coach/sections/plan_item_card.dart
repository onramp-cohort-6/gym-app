import 'package:gymhive/features/coach/coach_format.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

class PlanItemCard extends StatelessWidget {
  const PlanItemCard({
    required this.item,
    required this.currency,
    required this.onViewService,
    super.key,
  });

  final CoachPlanItem item;
  final String currency;
  final VoidCallback? onViewService;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final startsAt = item.startsAt;
    final coach = item.coachName;

    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        spacing: AppSpacing.xs,
        children: [
          AppStatusBadge(
            label: item.isBookable
                ? l10n.coachBookable
                : l10n.coachNoBookingNeeded,
          ),
          Text(item.title, style: textTheme.titleMedium),
          if (coach != null) Text(coach, style: textTheme.bodySmall),
          if (startsAt != null)
            Text(
              sessionTimeText(context, startsAt),
              style: textTheme.bodySmall,
            ),
          if (item.isBookable)
            Text(
              '${coachPriceText(context, item.price, currency)} · '
              '${item.requiresApproval ? l10n.coachNeedsApproval : l10n.coachInstantConfirmation}',
              style: textTheme.labelLarge,
            ),
          Text(item.note, style: textTheme.bodyMedium),
          if (onViewService != null)
            AppButton(
              label: l10n.coachViewService,
              variant: AppButtonVariant.link,
              expand: false,
              onPressed: onViewService,
            ),
        ],
      ),
    );
  }
}
