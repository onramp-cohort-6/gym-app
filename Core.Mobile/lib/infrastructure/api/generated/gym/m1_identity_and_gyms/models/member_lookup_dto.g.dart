// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'member_lookup_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MemberLookupDto _$MemberLookupDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['userId', 'displayName', 'avatarUrl', 'memberNumber'],
    disallowNullValues: const ['userId', 'displayName'],
  );
  return MemberLookupDto(
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    memberNumber: json['memberNumber'] as String?,
    additionalProperties:
        MemberLookupDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MemberLookupDto._readExtras(
            MemberLookupDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MemberLookupDtoToJson(MemberLookupDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'memberNumber': instance.memberNumber,
    };
