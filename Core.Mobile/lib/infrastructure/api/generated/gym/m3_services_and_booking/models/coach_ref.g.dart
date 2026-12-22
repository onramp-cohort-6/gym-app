// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'coach_ref.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CoachRef _$CoachRefFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['userId', 'displayName', 'avatarUrl', 'title'],
    disallowNullValues: const ['userId', 'displayName'],
  );
  return CoachRef(
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    title: json['title'] as String?,
    additionalProperties: CoachRef._extras(json, 'additionalProperties') == null
        ? const {}
        : CoachRef._readExtras(CoachRef._extras(json, 'additionalProperties')),
  );
}

Map<String, dynamic> _$CoachRefToJson(CoachRef instance) => <String, dynamic>{
  'userId': instance.userId,
  'displayName': instance.displayName,
  'avatarUrl': instance.avatarUrl,
  'title': instance.title,
};
