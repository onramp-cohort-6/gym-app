// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'gym_member_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

GymMemberRowDto _$GymMemberRowDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'userId',
      'displayName',
      'avatarUrl',
      'roleName',
      'points',
      'lastVisitAt',
      'subscriptionStatus',
    ],
    disallowNullValues: const ['userId', 'displayName', 'roleName', 'points'],
  );
  return GymMemberRowDto(
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    roleName: json['roleName'] as String,
    points: GymMemberRowDto._read_points(json['points']),
    lastVisitAt: json['lastVisitAt'] as String?,
    subscriptionStatus: GymMemberRowDto._read_subscriptionStatus(
      json['subscriptionStatus'],
    ),
    additionalProperties:
        GymMemberRowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : GymMemberRowDto._readExtras(
            GymMemberRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$GymMemberRowDtoToJson(GymMemberRowDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'roleName': instance.roleName,
      'points': ?GymMemberRowDto._write_points(instance.points),
      'lastVisitAt': instance.lastVisitAt,
      'subscriptionStatus': GymMemberRowDto._write_subscriptionStatus(
        instance.subscriptionStatus,
      ),
    };
