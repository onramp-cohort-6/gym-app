import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/partners/partners_models.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';

/// The search text and chips of the find partners page. Cleared on a gym
/// switch and when the page closes.
final partnerFiltersProvider =
    NotifierProvider.autoDispose<PartnerFiltersNotifier, PartnerFilters>(
      PartnerFiltersNotifier.new,
    );

class PartnerFiltersNotifier extends Notifier<PartnerFilters> {
  @override
  PartnerFilters build() {
    ref.watch(activeGymIdProvider);
    return const PartnerFilters();
  }

  void search(String text) {
    final search = text.trim();
    if (search == state.search) return;
    state = PartnerFilters(
      search: search,
      level: state.level,
      time: state.time,
    );
  }

  /// Choosing the selected level again removes the limit.
  void toggleLevel(ExperienceLevel level) => state = PartnerFilters(
    search: state.search,
    level: state.level == level ? null : level,
    time: state.time,
  );

  /// Choosing the selected time again removes the limit.
  void toggleTime(TrainingTime time) => state = PartnerFilters(
    search: state.search,
    level: state.level,
    time: state.time == time ? null : time,
  );
}

/// The members looking for a partner in the active gym that match the filters.
final partnerSearchProvider =
    AsyncNotifierProvider.autoDispose<PartnerSearchNotifier, PartnerResults>(
      PartnerSearchNotifier.new,
      // The page has its own "Try again".
      retry: (_, _) => null,
    );

class PartnerSearchNotifier extends AsyncNotifier<PartnerResults> {
  /// Goes up on every new search, so a late "load more" of the old one is
  /// dropped.
  var _generation = 0;

  @override
  Future<PartnerResults> build() async {
    _generation++;
    ref.watch(activeGymIdProvider);
    ref.watch(partnerFiltersProvider);
    final page = await _page(null);
    return PartnerResults(members: page.items, nextCursor: page.nextCursor);
  }

  Future<CursorPage<PartnerSearchRowDto>> _page(String? cursor) {
    final filters = ref.read(partnerFiltersProvider);
    return ref
        .read(partnersApiProvider)
        .search(
          search: filters.search.isEmpty ? null : filters.search,
          level: filters.level,
          time: filters.time?.time,
          cursor: cursor,
        );
  }

  /// Adds the next page. Answers false when it could not be read; the members
  /// already shown stay.
  Future<bool> loadMore() async {
    final current = state.value;
    if (current == null ||
        current.nextCursor == null ||
        current.isLoadingMore) {
      return true;
    }
    final generation = _generation;
    state = AsyncData(current.copyWith(isLoadingMore: true));
    try {
      final page = await _page(current.nextCursor);
      if (!ref.mounted || generation != _generation) return true;
      state = AsyncData(
        PartnerResults(
          members: [...current.members, ...page.items],
          nextCursor: page.nextCursor,
        ),
      );
      return true;
    } on ApiException {
      if (!ref.mounted || generation != _generation) return true;
      state = AsyncData(current);
      return false;
    }
  }
}

/// How many received requests wait for an answer, from the newest page (they
/// expire after a week, so they are all there). Zero when it cannot be read:
/// the button then shows no number.
final waitingRequestsProvider = FutureProvider.autoDispose<int>((ref) async {
  ref.watch(activeGymIdProvider);
  try {
    final page = await ref
        .read(partnersApiProvider)
        .requests(PartnerRequestDirection.incoming);
    return page.items
        .where((r) => r.status == PartnerRequestStatus.pending)
        .length;
  } on ApiException {
    return 0;
  }
}, retry: (_, _) => null);
