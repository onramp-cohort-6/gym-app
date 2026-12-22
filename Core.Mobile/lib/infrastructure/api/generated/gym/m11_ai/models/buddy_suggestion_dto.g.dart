// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'buddy_suggestion_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BuddySuggestionDto _$BuddySuggestionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'userId',
      'displayName',
      'avatarUrl',
      'goals',
      'experienceLevel',
      'preferredTimes',
      'explanation',
      'sharedFactors',
    ],
    disallowNullValues: const [
      'id',
      'userId',
      'displayName',
      'preferredTimes',
      'explanation',
      'sharedFactors',
    ],
  );
  return BuddySuggestionDto(
    id: json['id'] as String,
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    goals: json['goals'] as String?,
    experienceLevel: BuddySuggestionDto._read_experienceLevel(
      json['experienceLevel'],
    ),
    preferredTimes: (json['preferredTimes'] as List<dynamic>)
        .map((e) => PreferredTimeSlot.fromJson(e as Map<String, dynamic>))
        .toList(),
    explanation: json['explanation'] as String,
    sharedFactors: (json['sharedFactors'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    additionalProperties:
        BuddySuggestionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BuddySuggestionDto._readExtras(
            BuddySuggestionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BuddySuggestionDtoToJson(BuddySuggestionDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'userId': instance.userId,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'goals': instance.goals,
      'experienceLevel': BuddySuggestionDto._write_experienceLevel(
        instance.experienceLevel,
      ),
      'preferredTimes': instance.preferredTimes.map((e) => e.toJson()).toList(),
      'explanation': instance.explanation,
      'sharedFactors': instance.sharedFactors,
    };
