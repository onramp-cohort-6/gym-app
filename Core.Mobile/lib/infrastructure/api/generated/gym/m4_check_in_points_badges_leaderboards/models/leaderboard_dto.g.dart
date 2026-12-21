// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'leaderboard_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

LeaderboardDto _$LeaderboardDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['periodStart', 'periodEnd', 'entries', 'me'],
    disallowNullValues: const ['entries', 'me'],
  );
  return LeaderboardDto(
    periodStart: json['periodStart'] as String?,
    periodEnd: json['periodEnd'] as String?,
    entries: (json['entries'] as List<dynamic>)
        .map((e) => LeaderboardEntryDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    me: LeaderboardMeDto.fromJson(json['me'] as Map<String, dynamic>),
    additionalProperties:
        LeaderboardDto._extras(json, 'additionalProperties') == null
        ? const {}
        : LeaderboardDto._readExtras(
            LeaderboardDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$LeaderboardDtoToJson(LeaderboardDto instance) =>
    <String, dynamic>{
      'periodStart': instance.periodStart,
      'periodEnd': instance.periodEnd,
      'entries': instance.entries.map((e) => e.toJson()).toList(),
      'me': instance.me.toJson(),
    };
