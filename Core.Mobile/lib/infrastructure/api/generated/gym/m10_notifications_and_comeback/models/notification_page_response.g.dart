// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'notification_page_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

NotificationPageResponse _$NotificationPageResponseFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'items',
      'totalCount',
      'unreadCount',
      'page',
      'pageSize',
      'totalPages',
    ],
    disallowNullValues: const [
      'items',
      'totalCount',
      'unreadCount',
      'page',
      'pageSize',
      'totalPages',
    ],
  );
  return NotificationPageResponse(
    items: (json['items'] as List<dynamic>)
        .map((e) => NotificationInboxRow.fromJson(e as Map<String, dynamic>))
        .toList(),
    totalCount: NotificationPageResponse._read_totalCount(json['totalCount']),
    unreadCount: NotificationPageResponse._read_unreadCount(
      json['unreadCount'],
    ),
    page: NotificationPageResponse._read_page(json['page']),
    pageSize: NotificationPageResponse._read_pageSize(json['pageSize']),
    totalPages: NotificationPageResponse._read_totalPages(json['totalPages']),
    additionalProperties:
        NotificationPageResponse._extras(json, 'additionalProperties') == null
        ? const {}
        : NotificationPageResponse._readExtras(
            NotificationPageResponse._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$NotificationPageResponseToJson(
  NotificationPageResponse instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'totalCount': ?NotificationPageResponse._write_totalCount(
    instance.totalCount,
  ),
  'unreadCount': ?NotificationPageResponse._write_unreadCount(
    instance.unreadCount,
  ),
  'page': ?NotificationPageResponse._write_page(instance.page),
  'pageSize': ?NotificationPageResponse._write_pageSize(instance.pageSize),
  'totalPages': ?NotificationPageResponse._write_totalPages(
    instance.totalPages,
  ),
};
