import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show NotificationInboxRow, NotificationPageResponse, NotificationType;

/// Which notifications the inbox lists.
enum InboxFilter {
  all('All'),
  unread('Unread'),
  archived('Archived');

  const InboxFilter(this.wire);

  final String wire;
}

/// The member's notification inbox (M10, `/notifications`). Every method throws [ApiException] on failure.
///
/// Serves #79 (notifications screen, read and read-all).
class NotificationsApi {
  NotificationsApi(this._client);

  final M10NotificationsAndComebackClient _client;

  /// One page of the inbox, newest first, with the unread count. [page] is 1-based; null uses the server's
  /// default.
  Future<NotificationPageResponse> inbox({
    InboxFilter filter = InboxFilter.all,
    NotificationType? type,
    int? page,
    int? pageSize,
  }) => guard(
    () async => requirePayload(
      (await _client.notificationsGetInbox(
        filter: filter.wire,
        type: type,
        page: page,
        pageSize: pageSize,
      )).payload,
    ),
  );

  Future<int> unreadCount() => guard(
    () async =>
        requirePayload((await _client.notificationsGetUnreadCount()).payload),
  );

  /// [id] is the inbox row's [NotificationInboxRow.id], not its `notificationId`.
  Future<void> markRead(String id) async {
    await guard(() => _client.notificationsMarkRead(id: id));
  }

  Future<void> markAllRead() async {
    await guard(_client.notificationsMarkAllRead);
  }

  /// [id] is the inbox row's [NotificationInboxRow.id].
  Future<void> archive(String id) async {
    await guard(() => _client.notificationsArchive(id: id));
  }

  /// Removes the row from the member's inbox. [id] is the inbox row's [NotificationInboxRow.id].
  Future<void> delete(String id) async {
    await guard(() => _client.notificationsDeleteOwn(id: id));
  }
}

final notificationsApiProvider = Provider<NotificationsApi>(
  (ref) =>
      NotificationsApi(ref.watch(gymApiProvider).m10NotificationsAndComeback),
);

/// The row's timestamps as UTC [DateTime]s. A malformed value throws a [FormatException].
extension NotificationInboxRowDates on NotificationInboxRow {
  DateTime get deliveredAtUtc => parseApiTimestamp(deliveredAt);

  DateTime? get readAtUtc => parseApiTimestampOrNull(readAt);

  DateTime? get expiresAtUtc => parseApiTimestampOrNull(expiresAt);
}
