import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/check_in_revision_provider.dart';
import 'package:gymhive/app/preferences_revision_provider.dart';
import 'package:gymhive/features/challenges/challenges_models.dart';
import 'package:gymhive/infrastructure/api/challenges_api.dart';

/// The active gym's challenges with one status.
final challengesProvider = FutureProvider.autoDispose
    .family<List<ChallengeListItemDto>, ChallengeStatus>((ref, status) {
      ref.watch(activeGymIdProvider);
      return ref.watch(challengesApiProvider).list(status);
    }, retry: (_, _) => null);

/// One challenge. A check-in can change the member's score, so it is read
/// again after one.
final challengeProvider = FutureProvider.autoDispose
    .family<ChallengeDto, String>((ref, id) {
      ref.watch(activeGymIdProvider);
      ref.watch(checkInRevisionProvider);
      return ref.watch(challengesApiProvider).challenge(id);
    }, retry: (_, _) => null);

/// The standings of one challenge, page by page.
final standingsProvider = AsyncNotifierProvider.autoDispose
    .family<StandingsNotifier, StandingsState, String>(
      StandingsNotifier.new,
      retry: (_, _) => null,
    );

class StandingsNotifier extends AsyncNotifier<StandingsState> {
  StandingsNotifier(this.challengeId);

  final String challengeId;

  /// Goes up on every new first page, so a late "load more" of the old list
  /// is dropped.
  var _generation = 0;

  @override
  Future<StandingsState> build() async {
    _generation++;
    ref.watch(activeGymIdProvider);
    ref.watch(checkInRevisionProvider);
    // Hiding from the leaderboard hides the member here too.
    ref.watch(preferencesRevisionProvider);
    final page = await ref.read(challengesApiProvider).standings(challengeId);
    return StandingsState(rows: page.items, nextCursor: page.nextCursor);
  }

  /// Adds the next page. The rows already shown stay when it fails.
  Future<void> loadMore() async {
    final current = state.value;
    if (state.isLoading ||
        current == null ||
        current.nextCursor == null ||
        current.isLoadingMore) {
      return;
    }
    final generation = _generation;
    state = AsyncData(
      StandingsState(
        rows: current.rows,
        nextCursor: current.nextCursor,
        isLoadingMore: true,
      ),
    );
    StandingsState next;
    try {
      final page = await ref
          .read(challengesApiProvider)
          .standings(challengeId, cursor: current.nextCursor);
      next = StandingsState(
        rows: [...current.rows, ...page.items],
        nextCursor: page.nextCursor,
      );
    } on ApiException {
      next = StandingsState(
        rows: current.rows,
        nextCursor: current.nextCursor,
        loadMoreFailed: true,
      );
    }
    if (!ref.mounted || generation != _generation) return;
    state = AsyncData(next);
  }
}

/// Joins or leaves one challenge. The state is true while it runs.
final participationProvider = NotifierProvider.autoDispose
    .family<ParticipationNotifier, bool, String>(ParticipationNotifier.new);

class ParticipationNotifier extends Notifier<bool> {
  ParticipationNotifier(this.challengeId);

  final String challengeId;

  @override
  bool build() {
    ref.watch(activeGymIdProvider);
    return false;
  }

  /// Answers the failure, or null when it worked. A second tap while one runs
  /// does nothing.
  Future<ApiException?> set({required bool joined}) async {
    if (state) return null;
    state = true;
    // The page may be closed before the answer arrives.
    final keepAlive = ref.keepAlive();
    try {
      final api = ref.read(challengesApiProvider);
      await (joined ? api.join(challengeId) : api.leave(challengeId));
      _readAgain();
      return null;
    } on ApiException catch (error) {
      // It ended meanwhile: the page shows that after a new read.
      if (error.code == 'Challenge.NotActive') _readAgain();
      return error;
    } finally {
      state = false;
      keepAlive.close();
    }
  }

  void _readAgain() {
    ref
      ..invalidate(challengeProvider(challengeId))
      ..invalidate(standingsProvider(challengeId))
      ..invalidate(challengesProvider);
  }
}
