import 'package:gymhive/features/services/services_format.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The label of each status.
String bookingStatusLabel(AppLocalizations l10n, BookingStatus status) =>
    switch (status) {
      BookingStatus.requested => l10n.bookingStatusRequested,
      BookingStatus.approved => l10n.bookingStatusApproved,
      BookingStatus.rejected => l10n.bookingStatusRejected,
      BookingStatus.withdrawn => l10n.bookingStatusWithdrawn,
      BookingStatus.cancelRequested => l10n.bookingStatusCancelRequested,
      BookingStatus.cancelled => l10n.bookingStatusCancelled,
      BookingStatus.attended => l10n.bookingStatusAttended,
      BookingStatus.noShow => l10n.bookingStatusNoShow,
      BookingStatus.unknown => l10n.bookingStatusUnknown,
    };

/// The chip colour. The label always says the status too, so colour is never
/// the only signal.
AppStatus bookingStatusColor(BookingStatus status) => switch (status) {
  BookingStatus.approved || BookingStatus.attended => AppStatus.success,
  BookingStatus.requested || BookingStatus.cancelRequested => AppStatus.warning,
  BookingStatus.rejected ||
  BookingStatus.cancelled ||
  BookingStatus.noShow => AppStatus.error,
  BookingStatus.withdrawn || BookingStatus.unknown => AppStatus.neutral,
};

/// One booking: service, status chip, coach, time and the one action that is
/// allowed (withdraw while Requested, request cancel after approval).
class BookingCard extends StatelessWidget {
  const BookingCard({
    required this.booking,
    this.onWithdraw,
    this.onRequestCancel,
    super.key,
  });

  final MyBooking booking;

  /// Null while withdraw is not connected: the button is not shown.
  final VoidCallback? onWithdraw;
  final VoidCallback? onRequestCancel;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // Read as one label: service, status, coach and gym time. The action stays its own button.
          MergeSemantics(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: Text(
                        kindText(l10n, booking.kind),
                        style: textTheme.labelMedium,
                      ),
                    ),
                    AppStatusBadge(
                      label: bookingStatusLabel(l10n, booking.status),
                      status: bookingStatusColor(booking.status),
                    ),
                  ],
                ),
                const SizedBox(height: AppSpacing.xs),
                Text(booking.serviceName, style: textTheme.titleMedium),
                if (booking.coachName != null)
                  Text(
                    l10n.bookingWithCoach(booking.coachName!),
                    style: textTheme.bodySmall,
                  ),
                Text(
                  gymDayAndTimeText(context, booking.date, booking.time),
                  style: textTheme.bodySmall,
                ),
              ],
            ),
          ),
          if (booking.canWithdraw && onWithdraw != null) ...[
            const SizedBox(height: AppSpacing.md),
            AppButton(
              label: l10n.bookingWithdraw,
              variant: AppButtonVariant.secondary,
              onPressed: onWithdraw,
            ),
          ],
          if (booking.canCancel && onRequestCancel != null) ...[
            const SizedBox(height: AppSpacing.md),
            AppButton(
              label: l10n.bookingRequestCancel,
              variant: AppButtonVariant.secondary,
              onPressed: onRequestCancel,
            ),
          ],
        ],
      ),
    );
  }
}
