import 'package:gymhive/features/coach/coach_format.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// One bookable session: a tick box until it is booked, then its status.
class BookingItemCard extends StatelessWidget {
  const BookingItemCard({
    required this.item,
    required this.currency,
    required this.result,
    required this.isSelected,
    required this.onSelected,
    super.key,
  });

  final CoachPlanItem item;
  final String currency;
  final CoachBookingResult? result;
  final bool isSelected;

  /// Null while requests are being sent.
  final ValueChanged<bool>? onSelected;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final startsAt = item.startsAt;
    final coach = item.coachName;
    final answer = result;
    final isBooked = answer?.isBooked ?? false;

    final details = Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      spacing: AppSpacing.xs,
      children: [
        Text(item.title, style: textTheme.titleMedium),
        if (coach != null) Text(coach, style: textTheme.bodySmall),
        if (startsAt != null)
          Text(sessionTimeText(context, startsAt), style: textTheme.bodySmall),
        Text(
          '${coachPriceText(context, item.price, currency)} · '
          '${item.requiresApproval ? l10n.coachNeedsApproval : l10n.coachInstantConfirmation}',
          style: textTheme.labelLarge,
        ),
        if (answer != null)
          if (answer.errorCode case final code?)
            AppStatusBadge(
              label: bookingErrorText(l10n, code),
              status: AppStatus.error,
            )
          else if (answer.status == CoachBookingStatus.approved)
            AppStatusBadge(
              label: l10n.bookingStatusApproved,
              status: AppStatus.success,
            )
          else
            AppStatusBadge(
              label: l10n.bookingStatusRequested,
              status: AppStatus.warning,
            ),
      ],
    );

    return AppCard(
      child: isBooked
          ? SizedBox(width: double.infinity, child: details)
          : CheckboxListTile(
              contentPadding: EdgeInsetsDirectional.zero,
              controlAffinity: ListTileControlAffinity.leading,
              value: isSelected,
              onChanged: onSelected == null
                  ? null
                  : (value) => onSelected!(value ?? false),
              title: details,
            ),
    );
  }
}
