// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'challenge_participation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ChallengeParticipationDto _$ChallengeParticipationDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['challengeId', 'joined', 'joinedAt'],
    disallowNullValues: const ['challengeId', 'joined'],
  );
  return ChallengeParticipationDto(
    challengeId: json['challengeId'] as String,
    joined: json['joined'] as bool,
    joinedAt: json['joinedAt'] as String?,
    additionalProperties:
        ChallengeParticipationDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ChallengeParticipationDto._readExtras(
            ChallengeParticipationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ChallengeParticipationDtoToJson(
  ChallengeParticipationDto instance,
) => <String, dynamic>{
  'challengeId': instance.challengeId,
  'joined': instance.joined,
  'joinedAt': instance.joinedAt,
};
