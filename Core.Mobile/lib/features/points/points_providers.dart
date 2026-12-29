import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/check_in_revision_provider.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_repository.dart';
import 'package:gymhive/features/points/points_sample_data.dart';

/// The points data source. Sample data in debug builds; null in release
/// builds until the real API client (#65) lands, so the screens show a
/// coming-soon state there and make no request.
final pointsRepositoryProvider = Provider<PointsRepository?>(
  (ref) => kDebugMode ? SamplePointsRepository() : null,
);

/// `GET /me/points`. Throws when there is no data source; the page checks
/// [pointsRepositoryProvider] first. Loads again after a gym switch and after
/// a check-in, and every time the page is opened again.
final myPointsProvider = FutureProvider.autoDispose<MyPoints>((ref) {
  ref.watch(activeGymIdProvider);
  ref.watch(checkInRevisionProvider);
  final repository = ref.watch(pointsRepositoryProvider);
  if (repository == null) throw StateError('No points data source.');
  return repository.getMyPoints();
});

/// The filter above the history: null is all, else earned or spent.
final pointsDirectionProvider =
    NotifierProvider<PointsDirectionNotifier, PointsDirection?>(
      PointsDirectionNotifier.new,
    );

class PointsDirectionNotifier extends Notifier<PointsDirection?> {
  @override
  PointsDirection? build() => null;

  void select(PointsDirection? direction) => state = direction;
}

/// The loaded history rows and the cursor for the next page.
class PointsHistory {
  const PointsHistory({
    required this.items,
    required this.nextCursor,
    this.isLoadingMore = false,
  });

  final List<PointsTransaction> items;
  final String? nextCursor;
  final bool isLoadingMore;

  bool get hasMore => nextCursor != null;
}

/// `GET /me/points/transactions` for the selected filter, page by page.
/// Starts again from the first page after a gym switch or a check-in.
final pointsHistoryProvider =
    AsyncNotifierProvider<PointsHistoryNotifier, PointsHistory>(
      PointsHistoryNotifier.new,
    );

class PointsHistoryNotifier extends AsyncNotifier<PointsHistory> {
  /// Goes up on every rebuild, so a page that arrives after a rebuild is
  /// dropped instead of joining the new list.
  var _generation = 0;

  @override
  Future<PointsHistory> build() async {
    _generation++;
    ref.watch(activeGymIdProvider);
    ref.watch(checkInRevisionProvider);
    final repository = ref.watch(pointsRepositoryProvider);
    if (repository == null) throw StateError('No points data source.');
    final page = await repository.getTransactions(
      direction: ref.watch(pointsDirectionProvider),
    );
    return PointsHistory(items: page.items, nextCursor: page.nextCursor);
  }

  /// Adds the next page. Does nothing while loading or on the last page.
  Future<void> loadMore() async {
    final current = state.value;
    final repository = ref.read(pointsRepositoryProvider);
    if (current == null ||
        repository == null ||
        !current.hasMore ||
        current.isLoadingMore) {
      return;
    }
    state = AsyncData(
      PointsHistory(
        items: current.items,
        nextCursor: current.nextCursor,
        isLoadingMore: true,
      ),
    );
    final direction = ref.read(pointsDirectionProvider);
    final generation = _generation;
    try {
      final page = await repository.getTransactions(
        cursor: current.nextCursor,
        direction: direction,
      );
      // The filter, the gym or the history changed meanwhile: build()
      // already loads the new list.
      if (generation != _generation) return;
      state = AsyncData(
        PointsHistory(
          items: [...current.items, ...page.items],
          nextCursor: page.nextCursor,
        ),
      );
    } catch (_) {
      // Keep what is loaded. Pull to refresh starts over.
      state = AsyncData(current);
    }
  }
}
