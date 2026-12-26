// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'gym_member_detail_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

GymMemberDetailDto _$GymMemberDetailDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'userId',
      'firstName',
      'lastName',
      'displayName',
      'avatarUrl',
      'memberNumber',
      'roleName',
      'status',
      'joinedAt',
      'points',
      'lifetimePoints',
      'levelName',
      'lastVisitAt',
      'currentSubscription',
      'openDues',
    ],
    disallowNullValues: const [
      'userId',
      'firstName',
      'lastName',
      'displayName',
      'roleName',
      'status',
      'joinedAt',
      'points',
      'lifetimePoints',
      'levelName',
      'openDues',
    ],
  );
  return GymMemberDetailDto(
    userId: json['userId'] as String,
    firstName: json['firstName'] as String,
    lastName: json['lastName'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    memberNumber: json['memberNumber'] as String?,
    roleName: json['roleName'] as String,
    status: GymMemberDetailDto._read_status(json['status']),
    joinedAt: json['joinedAt'] as String,
    points: GymMemberDetailDto._read_points(json['points']),
    lifetimePoints: GymMemberDetailDto._read_lifetimePoints(
      json['lifetimePoints'],
    ),
    levelName: json['levelName'] as String,
    lastVisitAt: json['lastVisitAt'] as String?,
    currentSubscription: json['currentSubscription'] == null
        ? null
        : SubscriptionDto.fromJson(
            json['currentSubscription'] as Map<String, dynamic>,
          ),
    openDues: (json['openDues'] as List<dynamic>)
        .map((e) => DueDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        GymMemberDetailDto._extras(json, 'additionalProperties') == null
        ? const {}
        : GymMemberDetailDto._readExtras(
            GymMemberDetailDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$GymMemberDetailDtoToJson(GymMemberDetailDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'firstName': instance.firstName,
      'lastName': instance.lastName,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'memberNumber': instance.memberNumber,
      'roleName': instance.roleName,
      'status': ?GymMemberDetailDto._write_status(instance.status),
      'joinedAt': instance.joinedAt,
      'points': ?GymMemberDetailDto._write_points(instance.points),
      'lifetimePoints': ?GymMemberDetailDto._write_lifetimePoints(
        instance.lifetimePoints,
      ),
      'levelName': instance.levelName,
      'lastVisitAt': instance.lastVisitAt,
      'currentSubscription': instance.currentSubscription?.toJson(),
      'openDues': instance.openDues.map((e) => e.toJson()).toList(),
    };
