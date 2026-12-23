import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/features/coach/coach_repository.dart';
import 'package:gymhive/features/coach/coach_sample_data.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show newIdempotencyKey;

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

/// The booking requests of one plan. Kept while the app runs, so coming back
/// shows the results instead of offering to send them again.
final coachBookingsProvider =
    NotifierProvider.family<CoachBookingsNotifier, CoachBookingsState, String>(
      CoachBookingsNotifier.new,
    );

class CoachBookingsState {
  const CoachBookingsState({this.results = const {}, this.isSending = false});

  /// By item id.
  final Map<String, CoachBookingResult> results;
  final bool isSending;
}

class CoachBookingsNotifier extends Notifier<CoachBookingsState> {
  CoachBookingsNotifier(this.planId);

  final String planId;

  /// The key of a send that got no answer, and the items it was for: the same
  /// items are retried with the same key.
  ({String key, Set<String> items})? _unanswered;

  @override
  CoachBookingsState build() {
    ref.watch(coachRepositoryProvider);
    _unanswered = null;
    return const CoachBookingsState();
  }

  /// Sends one request per item. Call it only after the member confirmed.
  /// Returns why nothing was sent, or null.
  Future<CoachFailure?> send(Set<String> itemIds) async {
    final repository = ref.read(coachRepositoryProvider);
    if (repository == null || state.isSending || itemIds.isEmpty) return null;
    final last = _unanswered;
    final key = last != null && setEquals(last.items, itemIds)
        ? last.key
        : newIdempotencyKey();
    _unanswered = (key: key, items: {...itemIds});
    final before = state.results;
    state = CoachBookingsState(results: before, isSending: true);
    try {
      final results = await repository.requestBookings(
        planId,
        itemIds.toList(),
        idempotencyKey: key,
      );
      _unanswered = null;
      state = CoachBookingsState(
        results: {...before, for (final r in results) r.itemId: r},
      );
      return null;
    } on Object catch (error) {
      state = CoachBookingsState(results: before);
      return error is CoachException ? error.failure : CoachFailure.offline;
    }
  }
}
