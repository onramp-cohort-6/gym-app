// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'my_profile_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MyProfileDto _$MyProfileDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'userId',
      'firstName',
      'lastName',
      'displayName',
      'avatarUrl',
      'username',
      'memberNumber',
      'bio',
      'goals',
      'experienceLevel',
      'preferredTimes',
      'dateOfBirth',
      'gender',
      'levelName',
      'lookingForPartner',
      'showOnLeaderboard',
      'pushEnabled',
      'inAppEnabled',
    ],
    disallowNullValues: const [
      'userId',
      'firstName',
      'lastName',
      'displayName',
      'preferredTimes',
      'levelName',
      'lookingForPartner',
      'showOnLeaderboard',
      'pushEnabled',
      'inAppEnabled',
    ],
  );
  return MyProfileDto(
    userId: json['userId'] as String,
    firstName: json['firstName'] as String,
    lastName: json['lastName'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    username: json['username'] as String?,
    memberNumber: json['memberNumber'] as String?,
    bio: json['bio'] as String?,
    goals: json['goals'] as String?,
    experienceLevel: MyProfileDto._read_experienceLevel(
      json['experienceLevel'],
    ),
    preferredTimes: (json['preferredTimes'] as List<dynamic>)
        .map((e) => PreferredTimeSlot.fromJson(e as Map<String, dynamic>))
        .toList(),
    dateOfBirth: json['dateOfBirth'] as String?,
    gender: MyProfileDto._read_gender(json['gender']),
    levelName: json['levelName'] as String,
    lookingForPartner: json['lookingForPartner'] as bool,
    showOnLeaderboard: json['showOnLeaderboard'] as bool,
    pushEnabled: json['pushEnabled'] as bool,
    inAppEnabled: json['inAppEnabled'] as bool,
    additionalProperties:
        MyProfileDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MyProfileDto._readExtras(
            MyProfileDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MyProfileDtoToJson(MyProfileDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'firstName': instance.firstName,
      'lastName': instance.lastName,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'username': instance.username,
      'memberNumber': instance.memberNumber,
      'bio': instance.bio,
      'goals': instance.goals,
      'experienceLevel': MyProfileDto._write_experienceLevel(
        instance.experienceLevel,
      ),
      'preferredTimes': instance.preferredTimes.map((e) => e.toJson()).toList(),
      'dateOfBirth': instance.dateOfBirth,
      'gender': MyProfileDto._write_gender(instance.gender),
      'levelName': instance.levelName,
      'lookingForPartner': instance.lookingForPartner,
      'showOnLeaderboard': instance.showOnLeaderboard,
      'pushEnabled': instance.pushEnabled,
      'inAppEnabled': instance.inAppEnabled,
    };
