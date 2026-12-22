// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'member_ref.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MemberRef _$MemberRefFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['userId', 'displayName', 'avatarUrl'],
    disallowNullValues: const ['userId', 'displayName'],
  );
  return MemberRef(
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    additionalProperties:
        MemberRef._extras(json, 'additionalProperties') == null
        ? const {}
        : MemberRef._readExtras(
            MemberRef._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MemberRefToJson(MemberRef instance) => <String, dynamic>{
  'userId': instance.userId,
  'displayName': instance.displayName,
  'avatarUrl': instance.avatarUrl,
};
