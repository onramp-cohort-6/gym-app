// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'blocked_person_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BlockedPersonDto _$BlockedPersonDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'userId',
      'displayName',
      'avatarUrl',
      'blockedAt',
      'blockedByName',
    ],
    disallowNullValues: const ['userId', 'displayName', 'blockedAt'],
  );
  return BlockedPersonDto(
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    blockedAt: json['blockedAt'] as String,
    blockedByName: json['blockedByName'] as String?,
    additionalProperties:
        BlockedPersonDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BlockedPersonDto._readExtras(
            BlockedPersonDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BlockedPersonDtoToJson(BlockedPersonDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'blockedAt': instance.blockedAt,
      'blockedByName': instance.blockedByName,
    };
