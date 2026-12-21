// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'leaderboard_me_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

LeaderboardMeDto _$LeaderboardMeDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['rank', 'points', 'isHidden'],
    disallowNullValues: const ['points', 'isHidden'],
  );
  return LeaderboardMeDto(
    rank: LeaderboardMeDto._read_rank(json['rank']),
    points: LeaderboardMeDto._read_points(json['points']),
    isHidden: json['isHidden'] as bool,
    additionalProperties:
        LeaderboardMeDto._extras(json, 'additionalProperties') == null
        ? const {}
        : LeaderboardMeDto._readExtras(
            LeaderboardMeDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$LeaderboardMeDtoToJson(LeaderboardMeDto instance) =>
    <String, dynamic>{
      'rank': LeaderboardMeDto._write_rank(instance.rank),
      'points': ?LeaderboardMeDto._write_points(instance.points),
      'isHidden': instance.isHidden,
    };
