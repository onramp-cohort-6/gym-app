// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_my_profile_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdateMyProfileRequest _$UpdateMyProfileRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'firstName',
      'lastName',
      'bio',
      'goals',
      'experienceLevel',
      'preferredTimes',
      'dateOfBirth',
      'gender',
    ],
    disallowNullValues: const ['firstName', 'lastName'],
  );
  return UpdateMyProfileRequest(
    firstName: json['firstName'] as String,
    lastName: json['lastName'] as String,
    bio: json['bio'] as String?,
    goals: json['goals'] as String?,
    experienceLevel: UpdateMyProfileRequest._read_experienceLevel(
      json['experienceLevel'],
    ),
    preferredTimes: (json['preferredTimes'] as List<dynamic>?)
        ?.map((e) => PreferredTimeSlot.fromJson(e as Map<String, dynamic>))
        .toList(),
    dateOfBirth: json['dateOfBirth'] as String?,
    gender: UpdateMyProfileRequest._read_gender(json['gender']),
    additionalProperties:
        UpdateMyProfileRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : UpdateMyProfileRequest._readExtras(
            UpdateMyProfileRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdateMyProfileRequestToJson(
  UpdateMyProfileRequest instance,
) => <String, dynamic>{
  'firstName': instance.firstName,
  'lastName': instance.lastName,
  'bio': instance.bio,
  'goals': instance.goals,
  'experienceLevel': UpdateMyProfileRequest._write_experienceLevel(
    instance.experienceLevel,
  ),
  'preferredTimes': instance.preferredTimes?.map((e) => e.toJson()).toList(),
  'dateOfBirth': instance.dateOfBirth,
  'gender': UpdateMyProfileRequest._write_gender(instance.gender),
};
