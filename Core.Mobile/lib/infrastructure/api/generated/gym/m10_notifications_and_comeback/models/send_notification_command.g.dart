// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'send_notification_command.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SendNotificationCommand _$SendNotificationCommandFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'title',
      'body',
      'type',
      'icon',
      'link',
      'metadata',
      'channels',
      'targeting',
      'scheduledAt',
      'expiresAt',
    ],
    disallowNullValues: const ['title', 'body', 'targeting'],
  );
  return SendNotificationCommand(
    title: json['title'] as String,
    body: json['body'] as String,
    type: SendNotificationCommand._read_type(json['type']),
    icon: json['icon'] as String?,
    link: json['link'] as String?,
    metadata: json['metadata'] as String?,
    channels: SendNotificationCommand._read_channels(json['channels']),
    targeting: NotificationTargeting.fromJson(
      json['targeting'] as Map<String, dynamic>,
    ),
    scheduledAt: json['scheduledAt'] as String?,
    expiresAt: json['expiresAt'] as String?,
    additionalProperties:
        SendNotificationCommand._extras(json, 'additionalProperties') == null
        ? const {}
        : SendNotificationCommand._readExtras(
            SendNotificationCommand._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SendNotificationCommandToJson(
  SendNotificationCommand instance,
) => <String, dynamic>{
  'title': instance.title,
  'body': instance.body,
  'type': SendNotificationCommand._write_type(instance.type),
  'icon': instance.icon,
  'link': instance.link,
  'metadata': instance.metadata,
  'channels': SendNotificationCommand._write_channels(instance.channels),
  'targeting': instance.targeting.toJson(),
  'scheduledAt': instance.scheduledAt,
  'expiresAt': instance.expiresAt,
};
