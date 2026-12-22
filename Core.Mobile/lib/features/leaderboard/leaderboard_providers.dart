import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/preferences_revision_provider.dart';
import 'package:gymhive/infrastructure/api/points_api.dart';

/// `GET /leaderboards` for one period. A gym switch drops it, and a saved
/// preference (being hidden or shown) reads it again. No automatic
/// retry: the page shows the failure with its own retry button.
final leaderboardProvider = FutureProvider.autoDispose
    .family<LeaderboardDto, LeaderboardPeriod>((ref, period) {
      ref.watch(activeGymIdProvider);
      ref.watch(preferencesRevisionProvider);
      return ref.watch(pointsApiProvider).leaderboard(period);
    }, retry: (retryCount, error) => null);
