import 'package:gymhive/features/shop/shop_format.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The confirmed reservation, with the number to show at the front desk.
class ReserveDoneView extends StatelessWidget {
  const ReserveDoneView({
    required this.reservation,
    required this.currency,
    required this.onViewReservations,
    required this.onBackToShop,
    super.key,
  });

  final CreatedReservation reservation;
  final String? currency;
  final VoidCallback onViewReservations;
  final VoidCallback onBackToShop;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final usedPoints = reservation.pointsSpent > 0;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.md,
      children: [
        AppCard(
          child: Semantics(
            liveRegion: true,
            child: Column(
              spacing: AppSpacing.sm,
              children: [
                const Icon(
                  Symbols.check_circle,
                  size: AppSizes.iconLg,
                  color: AppColors.successForeground,
                ),
                Text(l10n.shopReservedTitle, style: textTheme.headlineMedium),
                Text(
                  l10n.shopReservedNumber(reservation.number),
                  style: textTheme.titleLarge?.tabular,
                  textAlign: TextAlign.center,
                ),
                Text(
                  l10n.shopCollectBefore(
                    shopDateTime(context, reservation.expiresAt),
                  ),
                  textAlign: TextAlign.center,
                ),
                Text(
                  usedPoints
                      ? l10n.shopPaidPoints(
                          shopPoints(context, reservation.pointsSpent),
                        )
                      : l10n.shopDueAtCounter(
                          shopMoney(context, reservation.amountDue, currency),
                        ),
                  style: textTheme.titleSmall?.tabular,
                  textAlign: TextAlign.center,
                ),
                if (usedPoints)
                  Text(
                    l10n.shopYourBalance(
                      shopPoints(context, reservation.balance),
                    ),
                    style: textTheme.bodySmall?.tabular.copyWith(
                      color: AppColors.onSurfaceVariant,
                    ),
                  ),
              ],
            ),
          ),
        ),
        AppButton(
          label: l10n.screenMyReservations,
          onPressed: onViewReservations,
        ),
        AppButton(
          label: l10n.shopBackToShop,
          variant: AppButtonVariant.secondary,
          onPressed: onBackToShop,
        ),
      ],
    );
  }
}
