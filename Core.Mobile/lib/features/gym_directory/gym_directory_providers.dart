import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/features/gym_directory/gym_directory_repository.dart';

/// The directory data source. Sample data in debug builds; null in release
/// builds until the real one (#609) lands, so the screens show a coming-soon
/// state there and make no request.
///
/// Nothing here reads the session or the active gym: the directory is public.
final gymDirectoryRepositoryProvider = Provider<GymDirectoryRepository?>(
  (ref) => kDebugMode ? const FakeGymDirectoryRepository() : null,
);

/// Throws when there is no data source; the pages check
/// [gymDirectoryRepositoryProvider] first.
GymDirectoryRepository _repository(Ref ref) =>
    ref.watch(gymDirectoryRepositoryProvider) ??
    (throw StateError('No directory data.'));

/// The fixed cities and amenities.
final directoryOptionsProvider = FutureProvider<DirectoryOptions>(
  (ref) => _repository(ref).getOptions(),
  retry: (_, _) => null,
);

final directoryFiltersProvider =
    NotifierProvider.autoDispose<DirectoryFiltersNotifier, DirectoryFilters>(
      DirectoryFiltersNotifier.new,
    );

class DirectoryFiltersNotifier extends Notifier<DirectoryFilters> {
  @override
  DirectoryFilters build() => const DirectoryFilters();

  void search(String text) => state = state.withSearch(text.trim());

  /// Selecting the selected city again clears it.
  void toggleCity(String code) =>
      state = state.withCity(state.city == code ? null : code);

  void allCities() => state = state.withCity(null);

  void area(String text) => state = state.withArea(text.trim());

  void clear() => state = const DirectoryFilters();
}

/// The gyms loaded so far under the current filters.
class DirectoryList {
  const DirectoryList({
    required this.items,
    required this.page,
    required this.hasMore,
    this.isLoadingMore = false,
  });

  final List<DirectoryGymRow> items;

  /// The last page read.
  final int page;
  final bool hasMore;
  final bool isLoadingMore;

  DirectoryList copyWith({bool? isLoadingMore}) => DirectoryList(
    items: items,
    page: page,
    hasMore: hasMore,
    isLoadingMore: isLoadingMore ?? this.isLoadingMore,
  );
}

final directoryProvider =
    AsyncNotifierProvider.autoDispose<DirectoryNotifier, DirectoryList>(
      DirectoryNotifier.new,
      retry: (_, _) => null,
    );

class DirectoryNotifier extends AsyncNotifier<DirectoryList> {
  /// Counts the lists read, so a late next page is not added to another list.
  int _list = 0;

  @override
  Future<DirectoryList> build() async {
    _list++;
    final filters = ref.watch(directoryFiltersProvider);
    final result = await _repository(ref).getGyms(page: 1, filters: filters);
    return DirectoryList(
      items: result.items,
      page: 1,
      hasMore: result.page < result.totalPages,
    );
  }

  /// Adds the next page. False when it could not be loaded.
  Future<bool> loadMore() async {
    final current = state.value;
    if (current == null || !current.hasMore || current.isLoadingMore) {
      return true;
    }
    state = AsyncData(current.copyWith(isLoadingMore: true));
    final list = _list;
    try {
      final result = await _repository(ref).getGyms(
        page: current.page + 1,
        filters: ref.read(directoryFiltersProvider),
      );
      if (!ref.mounted || list != _list) return true;
      final known = {for (final row in current.items) row.gymId};
      state = AsyncData(
        DirectoryList(
          items: [
            ...current.items,
            for (final row in result.items)
              if (!known.contains(row.gymId)) row,
          ],
          page: result.page,
          hasMore: result.page < result.totalPages,
        ),
      );
      return true;
    } on Exception {
      if (!ref.mounted || list != _list) return true;
      state = AsyncData(current.copyWith(isLoadingMore: false));
      return false;
    }
  }
}

/// One gym's public profile.
final directoryGymProvider = FutureProvider.autoDispose
    .family<DirectoryGym, String>(
      (ref, gymId) => _repository(ref).getGym(gymId),
      retry: (_, _) => null,
    );
