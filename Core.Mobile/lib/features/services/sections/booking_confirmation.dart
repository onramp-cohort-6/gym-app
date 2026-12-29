import 'package:gymhive/features/services/services_format.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// What the member sees after booking: Requested, or Approved at once when
/// the service needs no approval.
class BookingConfirmation extends StatelessWidget {
  const BookingConfirmation({
    required this.booking,
    required this.onViewBookings,
    required this.onDone,
    super.key,
  });

  final BookingCreated booking;
  final VoidCallback onViewBookings;
  final VoidCallback onDone;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final approved = booking.status == BookingStatus.approved;
    return Padding(
      padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Icon(
            approved ? Symbols.check_circle : Symbols.hourglass_top,
            size: AppSizes.iconLg,
            color: approved ? AppColors.accent : AppColors.onSurfaceVariant,
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(
            approved ? l10n.bookingApprovedTitle : l10n.bookingRequestedTitle,
            textAlign: TextAlign.center,
            style: textTheme.headlineSmall,
          ),
          const SizedBox(height: AppSpacing.sm),
          Text(
            approved
                ? l10n.bookingApprovedMessage
                : l10n.bookingRequestedMessage,
            textAlign: TextAlign.center,
            style: textTheme.bodyMedium,
          ),
          const SizedBox(height: AppSpacing.md),
          Text(
            '${booking.serviceName}\n${gymDayAndTimeText(context, booking.date, booking.time)}',
            textAlign: TextAlign.center,
            style: textTheme.titleSmall,
          ),
          const SizedBox(height: AppSpacing.xl),
          AppButton(label: l10n.bookingViewMine, onPressed: onViewBookings),
          const SizedBox(height: AppSpacing.sm),
          AppButton(
            label: l10n.bookingDone,
            variant: AppButtonVariant.secondary,
            onPressed: onDone,
          ),
        ],
      ),
    );
  }
}
