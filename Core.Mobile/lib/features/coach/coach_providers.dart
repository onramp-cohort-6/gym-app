import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/features/coach/coach_repository.dart';
import 'package:gymhive/features/coach/coach_sample_data.dart';

/// Sample data in debug builds; null in release builds until the coach routes
/// exist, so the pages show a coming-soon state there and make no request.
/// A gym switch drops the plans of the gym that was left.
final coachRepositoryProvider = Provider<CoachRepository?>((ref) {
  ref.watch(activeGymIdProvider);
  return kDebugMode ? SampleCoachRepository() : null;
});

/// Throws when there is no data source; the page checks
/// [coachRepositoryProvider] first.
final coachProfileProvider = FutureProvider.autoDispose<CoachProfile>(
  (ref) => ref.watch(coachRepositoryProvider)!.profile(),
  retry: (_, _) => null,
);

/// Asks for a new plan. Its state is true while one is being made.
final coachGeneratorProvider =
    NotifierProvider.autoDispose<CoachGenerator, bool>(CoachGenerator.new);

class CoachGenerator extends Notifier<bool> {
  @override
  bool build() => false;

  /// The new plan, or null while another is being made. Throws
  /// [CoachException] when it fails.
  Future<CoachPlan?> generate(CoachPlanRequest request) async {
    final repository = ref.read(coachRepositoryProvider);
    if (repository == null || state) return null;
    state = true;
    try {
      return await repository.createPlan(request);
    } finally {
      if (ref.mounted) state = false;
    }
  }
}

final coachPlanProvider = AsyncNotifierProvider.autoDispose
    .family<CoachPlanNotifier, CoachPlan, String>(
      CoachPlanNotifier.new,
      retry: (_, _) => null,
    );

class CoachPlanNotifier extends AsyncNotifier<CoachPlan> {
  CoachPlanNotifier(this.id);

  final String id;

  @override
  Future<CoachPlan> build() => ref.watch(coachRepositoryProvider)!.plan(id);

  /// Accepts or declines. Returns why it failed, or null when it worked.
  Future<CoachFailure?> decide({required bool accept}) async {
    final repository = ref.read(coachRepositoryProvider)!;
    try {
      final plan = await (accept
          ? repository.accept(id)
          : repository.decline(id));
      if (ref.mounted) state = AsyncData(plan);
      return null;
    } on CoachException catch (error) {
      // Decided somewhere else: read it again.
      if (error.failure == CoachFailure.planNotDraft) ref.invalidateSelf();
      return error.failure;
    }
  }
}
