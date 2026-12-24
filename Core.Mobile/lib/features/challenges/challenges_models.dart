import 'package:gymhive/infrastructure/api/challenges_api.dart';

/// The standings loaded so far and where the next page starts.
class StandingsState {
  const StandingsState({
    required this.rows,
    this.nextCursor,
    this.isLoadingMore = false,
    this.loadMoreFailed = false,
  });

  final List<ChallengeStandingDto> rows;

  /// Null when every row is loaded.
  final String? nextCursor;
  final bool isLoadingMore;
  final bool loadMoreFailed;
}
