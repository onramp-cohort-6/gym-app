import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/coach/coach_format.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/features/coach/coach_providers.dart';
import 'package:gymhive/features/coach/coach_repository.dart';
import 'package:gymhive/features/coach/sections/booking_item_card.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Booking requests from a plan (screen 47). Nothing is sent until the member
/// picks sessions and confirms.
class CoachBookingsPage extends ConsumerStatefulWidget {
  const CoachBookingsPage({required this.coachPlanId, super.key});

  final String coachPlanId;

  @override
  ConsumerState<CoachBookingsPage> createState() => _CoachBookingsPageState();
}

class _CoachBookingsPageState extends ConsumerState<CoachBookingsPage> {
  /// The items the member unticked: everything starts ticked.
  final _skipped = <String>{};

  Future<void> _submit(Set<String> itemIds) async {
    final l10n = AppLocalizations.of(context);
    final sure = await showAppConfirmDialog(
      context,
      title: l10n.coachConfirmTitle,
      message: l10n.coachConfirmMessage(itemIds.length),
      confirmLabel: l10n.coachConfirmSend,
    );
    if (!sure || !mounted) return;
    final failure = await ref
        .read(coachBookingsProvider(widget.coachPlanId).notifier)
        .send(itemIds);
    if (failure != null && mounted) {
      showAppSnackBar(
        context,
        coachFailureText(l10n, failure),
        status: AppStatus.error,
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final appBar = AppTopBar(title: l10n.screenAiBookingRequests);
    final repository = ref.watch(coachRepositoryProvider);
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.aiCoach);
    if (repository == null || !isOn) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }
    final provider = coachPlanProvider(widget.coachPlanId);

    return Scaffold(
      appBar: appBar,
      body: switch (ref.watch(provider)) {
        AsyncData(:final value) => _requests(context, value, repository),
        AsyncError(:final error)
            when error is CoachException &&
                error.failure == CoachFailure.planNotFound =>
          AppStateView.empty(title: l10n.coachErrorNotFound),
        AsyncError() => AppStateView.error(
          onRetry: () => ref.invalidate(provider),
        ),
        _ => const AppStateView.loading(),
      },
    );
  }

  Widget _requests(
    BuildContext context,
    CoachPlan plan,
    CoachRepository repository,
  ) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    if (plan.status != CoachPlanStatus.accepted) {
      return AppStateView.empty(title: l10n.coachErrorNotAccepted);
    }
    final bookings = ref.watch(coachBookingsProvider(widget.coachPlanId));
    final items = [
      for (final item in plan.items)
        if (item.isBookable) item,
    ];
    // A refused item can be tried again; a booked one cannot.
    final open = [
      for (final item in items)
        if (!(bookings.results[item.id]?.isBooked ?? false)) item.id,
    ];
    final selected = {
      for (final id in open)
        if (!_skipped.contains(id)) id,
    };

    return SafeArea(
      top: false,
      child: ListView(
        padding: const EdgeInsetsDirectional.all(AppSpacing.page),
        children: [
          if (repository.usesSampleData) ...[
            AppBanner(message: l10n.sampleDataMessage),
            const SizedBox(height: AppSpacing.md),
          ],
          Text(l10n.coachBookingsIntro, style: textTheme.bodyMedium),
          const SizedBox(height: AppSpacing.md),
          for (final item in items) ...[
            BookingItemCard(
              item: item,
              currency: plan.currency,
              result: bookings.results[item.id],
              isSelected: selected.contains(item.id),
              onSelected: bookings.isSending
                  ? null
                  : (value) => setState(
                      () => value
                          ? _skipped.remove(item.id)
                          : _skipped.add(item.id),
                    ),
            ),
            const SizedBox(height: AppSpacing.md),
          ],
          if (open.isNotEmpty)
            AppButton(
              label: l10n.coachSubmitRequests(selected.length),
              isLoading: bookings.isSending,
              onPressed: selected.isEmpty ? null : () => _submit(selected),
            ),
          if (bookings.results.isNotEmpty) ...[
            const SizedBox(height: AppSpacing.sm),
            AppButton(
              label: l10n.coachGoToBookings,
              variant: AppButtonVariant.secondary,
              onPressed: () => context.go(AppRoutes.bookings),
            ),
          ],
        ],
      ),
    );
  }
}
