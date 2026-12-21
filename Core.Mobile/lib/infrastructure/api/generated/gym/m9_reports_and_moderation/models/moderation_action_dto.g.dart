// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'moderation_action_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ModerationActionDto _$ModerationActionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['action', 'byName', 'note', 'createdAt'],
    disallowNullValues: const ['action', 'byName', 'createdAt'],
  );
  return ModerationActionDto(
    action: ModerationActionDto._read_action(json['action']),
    byName: json['byName'] as String,
    note: json['note'] as String?,
    createdAt: json['createdAt'] as String,
    additionalProperties:
        ModerationActionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ModerationActionDto._readExtras(
            ModerationActionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ModerationActionDtoToJson(
  ModerationActionDto instance,
) => <String, dynamic>{
  'action': ?ModerationActionDto._write_action(instance.action),
  'byName': instance.byName,
  'note': instance.note,
  'createdAt': instance.createdAt,
};
