import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/coach/coach_format.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/features/coach/coach_providers.dart';
import 'package:gymhive/features/coach/coach_repository.dart';
import 'package:gymhive/features/coach/sections/plan_item_card.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The suggested week (screen 46). Accepting saves it for reference; it books
/// nothing.
class CoachPlanPage extends ConsumerStatefulWidget {
  const CoachPlanPage({required this.coachPlanId, super.key});

  final String coachPlanId;

  @override
  ConsumerState<CoachPlanPage> createState() => _CoachPlanPageState();
}

class _CoachPlanPageState extends ConsumerState<CoachPlanPage> {
  bool _isDeciding = false;

  Future<void> _decide({required bool accept}) async {
    final l10n = AppLocalizations.of(context);
    if (!accept) {
      final sure = await showAppConfirmDialog(
        context,
        title: l10n.coachDeclineTitle,
        message: l10n.coachDeclineMessage,
        confirmLabel: l10n.coachDecline,
        isDestructive: true,
      );
      if (!sure || !mounted) return;
    }
    setState(() => _isDeciding = true);
    CoachFailure? failure;
    try {
      failure = await ref
          .read(coachPlanProvider(widget.coachPlanId).notifier)
          .decide(accept: accept);
    } on Object {
      failure = CoachFailure.offline;
    }
    if (!mounted) return;
    setState(() => _isDeciding = false);
    if (failure != null) {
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
    final appBar = AppTopBar(title: l10n.screenAiCoachPlan);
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
        AsyncData(:final value) => _plan(context, value, repository),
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

  Widget _plan(
    BuildContext context,
    CoachPlan plan,
    CoachRepository repository,
  ) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final (statusLabel, status) = switch (plan.status) {
      CoachPlanStatus.draft => (l10n.coachStatusDraft, AppStatus.neutral),
      CoachPlanStatus.accepted => (l10n.coachStatusAccepted, AppStatus.success),
      CoachPlanStatus.declined => (l10n.coachStatusDeclined, AppStatus.error),
    };

    final bookable = plan.items.where((item) => item.isBookable).length;

    return SafeArea(
      top: false,
      child: ListView(
        padding: const EdgeInsetsDirectional.all(AppSpacing.page),
        children: [
          if (repository.usesSampleData) ...[
            AppBanner(message: l10n.sampleDataMessage),
            const SizedBox(height: AppSpacing.md),
          ],
          Align(
            alignment: AlignmentDirectional.centerStart,
            child: AppStatusBadge(label: statusLabel, status: status),
          ),
          const SizedBox(height: AppSpacing.sm),
          Text(planGoalText(l10n, plan.goal), style: textTheme.headlineSmall),
          const SizedBox(height: AppSpacing.sm),
          Text(plan.summary, style: textTheme.bodyMedium),
          const SizedBox(height: AppSpacing.md),
          AppBanner(message: plan.disclaimer, status: AppStatus.warning),
          const SizedBox(height: AppSpacing.md),
          for (final item in plan.items) ...[
            PlanItemCard(
              item: item,
              currency: plan.currency,
              onViewService: item.serviceId == null
                  ? null
                  : () => context.push(AppRoutes.service(item.serviceId!)),
            ),
            const SizedBox(height: AppSpacing.md),
          ],
          if (plan.status == CoachPlanStatus.draft) ...[
            Text(l10n.coachAcceptHint, style: textTheme.bodySmall),
            const SizedBox(height: AppSpacing.md),
            AppButton(
              label: l10n.coachAccept,
              isLoading: _isDeciding,
              onPressed: () => _decide(accept: true),
            ),
            const SizedBox(height: AppSpacing.sm),
            AppButton(
              label: l10n.coachDecline,
              variant: AppButtonVariant.secondary,
              onPressed: _isDeciding ? null : () => _decide(accept: false),
            ),
          ],
          if (plan.status == CoachPlanStatus.accepted && bookable > 0)
            AppButton(
              label: l10n.coachReviewBookings(bookable),
              onPressed: () =>
                  context.push(AppRoutes.coachBookingsFor(plan.id)),
            ),
        ],
      ),
    );
  }
}
