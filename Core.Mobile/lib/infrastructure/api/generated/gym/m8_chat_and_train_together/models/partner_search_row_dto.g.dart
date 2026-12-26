// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'partner_search_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PartnerSearchRowDto _$PartnerSearchRowDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'userId',
      'displayName',
      'avatarUrl',
      'goals',
      'experienceLevel',
      'preferredTimes',
      'requestState',
      'canRequestFrom',
    ],
    disallowNullValues: const [
      'userId',
      'displayName',
      'preferredTimes',
      'requestState',
    ],
  );
  return PartnerSearchRowDto(
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    goals: json['goals'] as String?,
    experienceLevel: PartnerSearchRowDto._read_experienceLevel(
      json['experienceLevel'],
    ),
    preferredTimes: (json['preferredTimes'] as List<dynamic>)
        .map((e) => PreferredTimeSlot.fromJson(e as Map<String, dynamic>))
        .toList(),
    requestState: PartnerSearchRowDto._read_requestState(json['requestState']),
    canRequestFrom: json['canRequestFrom'] as String?,
    additionalProperties:
        PartnerSearchRowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PartnerSearchRowDto._readExtras(
            PartnerSearchRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PartnerSearchRowDtoToJson(
  PartnerSearchRowDto instance,
) => <String, dynamic>{
  'userId': instance.userId,
  'displayName': instance.displayName,
  'avatarUrl': instance.avatarUrl,
  'goals': instance.goals,
  'experienceLevel': PartnerSearchRowDto._write_experienceLevel(
    instance.experienceLevel,
  ),
  'preferredTimes': instance.preferredTimes.map((e) => e.toJson()).toList(),
  'requestState': ?PartnerSearchRowDto._write_requestState(
    instance.requestState,
  ),
  'canRequestFrom': instance.canRequestFrom,
};
