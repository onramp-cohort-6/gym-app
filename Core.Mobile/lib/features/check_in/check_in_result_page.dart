import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/check_in/check_in_messages.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_providers.dart';
import 'package:gymhive/features/check_in/sections/check_in_refused_view.dart';
import 'package:gymhive/features/check_in/sections/check_in_success_view.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screens 19 and 20: what a check-in attempt ended with.
class CheckInResultPage extends ConsumerWidget {
  const CheckInResultPage({required this.outcome, super.key});

  final CheckInOutcome outcome;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final usesSampleData =
        ref.watch(checkInRepositoryProvider)?.usesSampleData ?? false;
    void close() =>
        context.canPop() ? context.pop() : context.go(AppRoutes.checkIn);

    final body = switch (outcome) {
      CheckInAccepted(:final result) => CheckInSuccessView(
        result: result,
        onDone: close,
        onViewPoints: () => context.go(AppRoutes.points),
        onViewBadges: () => context.go(AppRoutes.badges),
      ),
      CheckInRefused(:final refusal) => CheckInRefusedView(
        message: refusalMessage(
          l10n,
          refusal,
          checkedInAtTime: refusal == CheckInRefusal.alreadyToday
              ? _checkedInAtTime(context, ref)
              : null,
        ),
        icon: switch (refusal) {
          CheckInRefusal.locationDenied => Symbols.location_off,
          CheckInRefusal.tooFar => Symbols.wrong_location,
          CheckInRefusal.qrInvalid => Symbols.qr_code_2,
          CheckInRefusal.alreadyToday => Symbols.event_available,
        },
        isInformation: refusal == CheckInRefusal.alreadyToday,
        onNextStep: switch (refusal) {
          CheckInRefusal.tooFar || CheckInRefusal.qrInvalid => close,
          CheckInRefusal.locationDenied =>
            ref.read(locationSourceProvider).openLocationSettings,
          CheckInRefusal.alreadyToday => null,
        },
        onHome: () => context.go(AppRoutes.home),
      ),
    };

    return Scaffold(
      appBar: AppTopBar(
        title: switch (outcome) {
          CheckInAccepted() => l10n.screenCheckInSuccess,
          // Information, not an error, so it does not say "refused".
          CheckInRefused(refusal: CheckInRefusal.alreadyToday) =>
            l10n.navCheckIn,
          CheckInRefused() => l10n.screenCheckInRefused,
        },
        actions: [
          AppIconButton(
            icon: Symbols.close,
            label: l10n.close,
            onPressed: close,
          ),
        ],
      ),
      body: SafeArea(
        top: false,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (usesSampleData)
              Padding(
                padding: const EdgeInsetsDirectional.fromSTEB(
                  AppSpacing.page,
                  AppSpacing.sm,
                  AppSpacing.page,
                  0,
                ),
                child: AppBanner(message: l10n.sampleDataMessage),
              ),
            Expanded(child: body),
          ],
        ),
      ),
    );
  }

  /// Today's check-in time from the status; an error carries no payload.
  static String? _checkedInAtTime(BuildContext context, WidgetRef ref) {
    final at = ref.watch(checkInStatusProvider).value?.checkedInAt;
    if (at == null) return null;
    return formatCheckInTime(context, at);
  }
}
