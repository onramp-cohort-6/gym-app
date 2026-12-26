import 'package:gymhive/features/shop/sections/shop_photo.dart';
import 'package:gymhive/features/shop/shop_format.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// One reservation. The cancel button shows only when the server allows it.
class ReservationCard extends StatelessWidget {
  const ReservationCard({
    required this.reservation,
    required this.currency,
    required this.now,
    required this.isCancelling,
    required this.onCancel,
    super.key,
  });

  final ShopReservation reservation;
  final String? currency;

  /// For the time left to collect it.
  final DateTime now;
  final bool isCancelling;
  final VoidCallback onCancel;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final hint = textTheme.bodySmall?.tabular.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    final isOpen = reservation.status == ReservationStatus.reserved;
    final payment = _payment(context);
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            spacing: AppSpacing.md,
            children: [
              ClipRRect(
                borderRadius: AppRadii.md,
                child: SizedBox.square(
                  dimension: AppSizes.touchTarget,
                  child: ShopPhoto(url: reservation.photoUrl),
                ),
              ),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  spacing: AppSpacing.xs,
                  children: [
                    Text(reservation.itemName, style: textTheme.titleMedium),
                    Text(
                      l10n.reservationDetails(
                        reservation.number,
                        shopNumber(context, reservation.quantity),
                      ),
                      style: hint,
                    ),
                    if (payment != null)
                      Text(payment, style: textTheme.titleSmall?.tabular),
                    _StatusBadge(status: reservation.status),
                  ],
                ),
              ),
            ],
          ),
          if (isOpen)
            Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(_timeLeft(l10n), style: textTheme.titleSmall),
                Text(
                  l10n.shopCollectBefore(
                    shopDateTime(context, reservation.expiresAt),
                  ),
                  style: hint,
                ),
              ],
            )
          else
            Text(
              l10n.reservationMadeOn(
                shopDateTime(context, reservation.reservedAt),
              ),
              style: hint,
            ),
          if (reservation.canCancel)
            AppButton(
              label: l10n.reservationCancel,
              variant: AppButtonVariant.secondary,
              isLoading: isCancelling,
              onPressed: onCancel,
            )
          else if (isOpen)
            Text(l10n.shopCancelNotAllowed, style: hint),
        ],
      ),
    );
  }

  /// What was paid, is due or came back. Null when nothing was.
  String? _payment(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final points = shopPoints(context, reservation.pointsSpent);
    final price = shopMoney(context, reservation.amountDue, currency);
    final usedPoints = reservation.payWith == PayWith.points;
    return switch (reservation.status) {
      ReservationStatus.reserved =>
        usedPoints ? l10n.shopPaidPoints(points) : l10n.shopDueAtCounter(price),
      ReservationStatus.collected =>
        usedPoints
            ? l10n.shopPaidPoints(points)
            : l10n.reservationPaidAtCounter(price),
      ReservationStatus.cancelled || ReservationStatus.expired =>
        usedPoints ? l10n.reservationPointsReturned(points) : null,
      ReservationStatus.other => null,
    };
  }

  String _timeLeft(AppLocalizations l10n) {
    final left = reservation.expiresAt.difference(now);
    if (left <= Duration.zero) return l10n.reservationTimePassed;
    if (left.inHours > 0) return l10n.reservationHoursLeft(left.inHours);
    return l10n.reservationMinutesLeft(left.inMinutes + 1);
  }
}

class _StatusBadge extends StatelessWidget {
  const _StatusBadge({required this.status});

  final ReservationStatus status;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final (label, color) = switch (status) {
      ReservationStatus.reserved => (
        l10n.reservationStatusReserved,
        AppStatus.accent,
      ),
      ReservationStatus.collected => (
        l10n.reservationStatusCollected,
        AppStatus.success,
      ),
      ReservationStatus.cancelled => (
        l10n.reservationStatusCancelled,
        AppStatus.neutral,
      ),
      ReservationStatus.expired => (
        l10n.reservationStatusExpired,
        AppStatus.warning,
      ),
      ReservationStatus.other => (
        l10n.reservationStatusOther,
        AppStatus.neutral,
      ),
    };
    return AppStatusBadge(label: label, status: color);
  }
}

/// Asks before cancelling and says what happens to the points. True only when
/// the member confirms.
Future<bool> showCancelSheet(
  BuildContext context,
  ShopReservation reservation,
) async {
  final l10n = AppLocalizations.of(context);
  final confirmed = await showAppSheet<bool>(
    context,
    title: l10n.reservationCancelTitle,
    builder: (context) => Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.md,
      children: [
        Text(
          '${reservation.itemName} (${reservation.number})',
          style: Theme.of(context).textTheme.titleMedium,
        ),
        Text(
          reservation.payWith == PayWith.points
              ? l10n.reservationCancelPoints(
                  shopPoints(context, reservation.pointsSpent),
                )
              : l10n.reservationCancelCounter,
        ),
        AppButton(
          label: l10n.reservationCancel,
          variant: AppButtonVariant.destructive,
          onPressed: () => Navigator.pop(context, true),
        ),
        AppButton(
          label: l10n.reservationKeep,
          variant: AppButtonVariant.secondary,
          onPressed: () => Navigator.pop(context, false),
        ),
      ],
    ),
  );
  return confirmed ?? false;
}
