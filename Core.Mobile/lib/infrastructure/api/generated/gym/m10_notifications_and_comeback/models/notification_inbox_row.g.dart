// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'notification_inbox_row.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

NotificationInboxRow _$NotificationInboxRowFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'notificationId',
      'title',
      'body',
      'type',
      'icon',
      'link',
      'metadata',
      'isRead',
      'readAt',
      'isArchived',
      'deliveredAt',
      'expiresAt',
    ],
    disallowNullValues: const [
      'id',
      'notificationId',
      'title',
      'body',
      'isRead',
      'isArchived',
      'deliveredAt',
    ],
  );
  return NotificationInboxRow(
    id: json['id'] as String,
    notificationId: json['notificationId'] as String,
    title: json['title'] as String,
    body: json['body'] as String,
    type: NotificationInboxRow._read_type(json['type']),
    icon: json['icon'] as String?,
    link: json['link'] as String?,
    metadata: json['metadata'] as String?,
    isRead: json['isRead'] as bool,
    readAt: json['readAt'] as String?,
    isArchived: json['isArchived'] as bool,
    deliveredAt: json['deliveredAt'] as String,
    expiresAt: json['expiresAt'] as String?,
    entityType: json['entityType'] as String?,
    entityId: json['entityId'] as String?,
    additionalProperties:
        NotificationInboxRow._extras(json, 'additionalProperties') == null
        ? const {}
        : NotificationInboxRow._readExtras(
            NotificationInboxRow._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$NotificationInboxRowToJson(
  NotificationInboxRow instance,
) => <String, dynamic>{
  'id': instance.id,
  'notificationId': instance.notificationId,
  'title': instance.title,
  'body': instance.body,
  'type': NotificationInboxRow._write_type(instance.type),
  'icon': instance.icon,
  'link': instance.link,
  'metadata': instance.metadata,
  'isRead': instance.isRead,
  'readAt': instance.readAt,
  'isArchived': instance.isArchived,
  'deliveredAt': instance.deliveredAt,
  'expiresAt': instance.expiresAt,
  'entityType': ?instance.entityType,
  'entityId': ?instance.entityId,
};
