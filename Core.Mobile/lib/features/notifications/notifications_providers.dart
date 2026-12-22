import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/notifications/notifications_models.dart';
import 'package:gymhive/infrastructure/api/notifications_api.dart';

const _pageSize = 20;

final inboxFilterProvider =
    NotifierProvider.autoDispose<InboxFilterNotifier, InboxFilter>(
      InboxFilterNotifier.new,
    );

class InboxFilterNotifier extends Notifier<InboxFilter> {
  @override
  InboxFilter build() => InboxFilter.all;

  void select(InboxFilter filter) => state = filter;
}

/// The member's inbox under the chosen filter, read again on a gym switch. The
/// server does not filter by gym yet. No automatic retry: the page shows the
/// failure with its own retry.
final inboxProvider =
    AsyncNotifierProvider.autoDispose<InboxNotifier, InboxState>(
      InboxNotifier.new,
      retry: (_, _) => null,
    );

class InboxNotifier extends AsyncNotifier<InboxState> {
  /// Counts the lists read. This object outlives a change of tab or gym and a
  /// refresh, so an answer that arrives later checks it still has its list.
  int _list = 0;

  @override
  Future<InboxState> build() async {
    _list++;
    ref.watch(activeGymIdProvider);
    final filter = ref.watch(inboxFilterProvider);
    final page = await ref
        .watch(notificationsApiProvider)
        .inbox(filter: filter, page: 1, pageSize: _pageSize);
    return InboxState(
      items: page.items,
      unreadCount: page.unreadCount,
      hasMore: page.page < page.totalPages,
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
    final filter = ref.read(inboxFilterProvider);
    // Under the Unread filter a row read here has left the server's list, so
    // it does not count towards the pages already loaded.
    final onServer = filter == InboxFilter.unread
        ? current.items.where((row) => !current.isRead(row)).length
        : current.items.length;
    try {
      final page = await ref
          .read(notificationsApiProvider)
          .inbox(
            filter: filter,
            page: onServer ~/ _pageSize + 1,
            pageSize: _pageSize,
          );
      if (!ref.mounted || list != _list) return true;
      final latest = state.value ?? current;
      final known = {for (final row in latest.items) row.id};
      final added = [
        for (final row in page.items)
          if (!known.contains(row.id)) row,
      ];
      state = AsyncData(
        latest.copyWith(
          items: [...latest.items, ...added],
          unreadCount: page.unreadCount,
          hasMore: added.isNotEmpty && page.page < page.totalPages,
          isLoadingMore: false,
        ),
      );
      return true;
    } on ApiException {
      // A list that was replaced has nothing to report.
      if (list != _list) return true;
      if (ref.mounted) {
        state = AsyncData(
          (state.value ?? current).copyWith(isLoadingMore: false),
        );
      }
      return false;
    }
  }

  /// Marks one row read at once, and takes it back if the server refuses.
  Future<bool> markRead(String id) async {
    final current = state.value;
    if (current == null) return true;
    final row = current.items.where((row) => row.id == id).firstOrNull;
    if (row == null || current.isRead(row)) return true;
    state = AsyncData(
      current.copyWith(
        readHere: {...current.readHere, id},
        unreadCount: current.unreadCount > 0 ? current.unreadCount - 1 : 0,
      ),
    );
    final list = _list;
    try {
      await ref.read(notificationsApiProvider).markRead(id);
      return true;
    } on ApiException {
      final latest = ref.mounted && list == _list ? state.value : null;
      if (latest != null) {
        state = AsyncData(
          latest.copyWith(
            readHere: {...latest.readHere}..remove(id),
            unreadCount: latest.unreadCount + 1,
          ),
        );
      }
      return false;
    }
  }

  /// Marks every notification read, then reads the list again.
  Future<bool> markAllRead() async {
    final current = state.value;
    if (current == null || current.isMarkingAll) return true;
    state = AsyncData(current.copyWith(isMarkingAll: true));
    try {
      await ref.read(notificationsApiProvider).markAllRead();
      if (ref.mounted) ref.invalidateSelf();
      return true;
    } on ApiException {
      if (ref.mounted) {
        state = AsyncData(
          (state.value ?? current).copyWith(isMarkingAll: false),
        );
      }
      return false;
    }
  }
}
