// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'member_profile_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MemberProfileDto _$MemberProfileDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'userId',
      'displayName',
      'avatarUrl',
      'bio',
      'goals',
      'experienceLevel',
      'preferredTimes',
      'lookingForPartner',
      'level',
      'badges',
      'isPartner',
      'conversationId',
    ],
    disallowNullValues: const [
      'userId',
      'displayName',
      'preferredTimes',
      'lookingForPartner',
      'level',
      'badges',
      'isPartner',
    ],
  );
  return MemberProfileDto(
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    bio: json['bio'] as String?,
    goals: json['goals'] as String?,
    experienceLevel: MemberProfileDto._read_experienceLevel(
      json['experienceLevel'],
    ),
    preferredTimes: (json['preferredTimes'] as List<dynamic>)
        .map((e) => PreferredTimeSlot.fromJson(e as Map<String, dynamic>))
        .toList(),
    lookingForPartner: json['lookingForPartner'] as bool,
    level: LevelDto.fromJson(json['level'] as Map<String, dynamic>),
    badges: (json['badges'] as List<dynamic>)
        .map((e) => EarnedBadgeDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    isPartner: json['isPartner'] as bool,
    conversationId: json['conversationId'] as String?,
    additionalProperties:
        MemberProfileDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MemberProfileDto._readExtras(
            MemberProfileDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MemberProfileDtoToJson(MemberProfileDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'bio': instance.bio,
      'goals': instance.goals,
      'experienceLevel': MemberProfileDto._write_experienceLevel(
        instance.experienceLevel,
      ),
      'preferredTimes': instance.preferredTimes.map((e) => e.toJson()).toList(),
      'lookingForPartner': instance.lookingForPartner,
      'level': instance.level.toJson(),
      'badges': instance.badges.map((e) => e.toJson()).toList(),
      'isPartner': instance.isPartner,
      'conversationId': instance.conversationId,
    };
