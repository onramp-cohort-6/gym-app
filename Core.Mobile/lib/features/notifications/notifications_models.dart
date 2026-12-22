import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/notifications_api.dart';

/// The inbox as far as it has been loaded.
class InboxState {
  const InboxState({
    required this.items,
    required this.unreadCount,
    required this.hasMore,
    this.readHere = const {},
    this.isLoadingMore = false,
    this.isMarkingAll = false,
  });

  final List<NotificationInboxRow> items;
  final int unreadCount;
  final bool hasMore;

  /// Rows marked read since they were loaded.
  final Set<String> readHere;
  final bool isLoadingMore;
  final bool isMarkingAll;

  bool isRead(NotificationInboxRow row) =>
      row.isRead || readHere.contains(row.id);

  InboxState copyWith({
    List<NotificationInboxRow>? items,
    int? unreadCount,
    bool? hasMore,
    Set<String>? readHere,
    bool? isLoadingMore,
    bool? isMarkingAll,
  }) => InboxState(
    items: items ?? this.items,
    unreadCount: unreadCount ?? this.unreadCount,
    hasMore: hasMore ?? this.hasMore,
    readHere: readHere ?? this.readHere,
    isLoadingMore: isLoadingMore ?? this.isLoadingMore,
    isMarkingAll: isMarkingAll ?? this.isMarkingAll,
  );
}

/// The sections of the list, by the day a notification arrived.
enum InboxDay { today, yesterday, earlier }

/// [deliveredAt] against [now], both read on the phone's calendar.
InboxDay inboxDayOf(DateTime deliveredAt, DateTime now) {
  final local = deliveredAt.toLocal();
  final day = DateTime(local.year, local.month, local.day);
  if (!day.isBefore(DateTime(now.year, now.month, now.day))) {
    return InboxDay.today;
  }
  if (!day.isBefore(DateTime(now.year, now.month, now.day - 1))) {
    return InboxDay.yesterday;
  }
  return InboxDay.earlier;
}

final _linkTarget = RegExp(r'^/(bookings|posts)/([A-Za-z0-9-]+)$');

/// The app page a notification's [link] points to, or null when the app cannot
/// open it. A tap then only marks the notification read.
///
/// Reads the paths of [AppDeepLinks], with or without `gymhive://app`. The API
/// does not send `entityType` and `entityId` yet (#174).
String? inboxDestination(String? link) {
  if (link == null) return null;
  const prefix = '${AppDeepLinks.scheme}://${AppDeepLinks.host}';
  final path = link.startsWith(prefix) ? link.substring(prefix.length) : link;
  final match = _linkTarget.firstMatch(path);
  if (match == null) return null;
  final id = match[2]!;
  return match[1] == 'bookings' ? AppRoutes.booking(id) : AppRoutes.post(id);
}
