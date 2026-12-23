import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/features/coach/coach_providers.dart';
import 'package:gymhive/features/coach/sections/coach_form.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Plan your week (screen 45): goal, level and preferred times.
class CoachPage extends ConsumerStatefulWidget {
  const CoachPage({super.key});

  @override
  ConsumerState<CoachPage> createState() => _CoachPageState();
}

class _CoachPageState extends ConsumerState<CoachPage> {
  CoachFailure? _failure;

  Future<void> _generate(CoachPlanRequest request) async {
    setState(() => _failure = null);
    try {
      final plan = await ref
          .read(coachGeneratorProvider.notifier)
          .generate(request);
      if (plan != null && mounted) {
        await context.push(AppRoutes.coachPlan(plan.id));
      }
    } on CoachException catch (error) {
      if (mounted) setState(() => _failure = error.failure);
    } on Object {
      if (mounted) setState(() => _failure = CoachFailure.offline);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final appBar = AppTopBar(title: l10n.screenAiCoach);
    final repository = ref.watch(coachRepositoryProvider);
    final isOn = ref
        .watch(featureSwitchesProvider)
        .isEnabled(FeatureKeys.aiCoach);
    if (repository == null || !isOn) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    final isGenerating = ref.watch(coachGeneratorProvider);
    return Scaffold(
      appBar: appBar,
      body: switch (ref.watch(coachProfileProvider)) {
        AsyncData(:final value) => CoachForm(
          profile: value,
          showSampleNotice: repository.usesSampleData,
          isGenerating: isGenerating,
          failure: _failure,
          onGenerate: _generate,
        ),
        AsyncError() => AppStateView.error(
          onRetry: () => ref.invalidate(coachProfileProvider),
        ),
        _ => const AppStateView.loading(),
      },
    );
  }
}
