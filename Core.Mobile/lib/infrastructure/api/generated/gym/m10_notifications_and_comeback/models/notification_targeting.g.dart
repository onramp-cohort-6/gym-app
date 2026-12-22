// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'notification_targeting.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

NotificationTargeting _$NotificationTargetingFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, requiredKeys: const ['scope', 'workspaceIds', 'userIds']);
  return NotificationTargeting(
    scope: NotificationTargeting._read_scope(json['scope']),
    workspaceIds: (json['workspaceIds'] as List<dynamic>?)
        ?.map((e) => e as String)
        .toList(),
    userIds: (json['userIds'] as List<dynamic>?)
        ?.map((e) => e as String)
        .toList(),
    additionalProperties:
        NotificationTargeting._extras(json, 'additionalProperties') == null
        ? const {}
        : NotificationTargeting._readExtras(
            NotificationTargeting._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$NotificationTargetingToJson(
  NotificationTargeting instance,
) => <String, dynamic>{
  'scope': NotificationTargeting._write_scope(instance.scope),
  'workspaceIds': instance.workspaceIds,
  'userIds': instance.userIds,
};
