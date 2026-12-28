// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'member_removed_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MemberRemovedDto _$MemberRemovedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['userId', 'status', 'leftAt'],
    disallowNullValues: const ['userId', 'status', 'leftAt'],
  );
  return MemberRemovedDto(
    userId: json['userId'] as String,
    status: MemberRemovedDto._read_status(json['status']),
    leftAt: json['leftAt'] as String,
    additionalProperties:
        MemberRemovedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MemberRemovedDto._readExtras(
            MemberRemovedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MemberRemovedDtoToJson(MemberRemovedDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'status': ?MemberRemovedDto._write_status(instance.status),
      'leftAt': instance.leftAt,
    };
