// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'leaderboard_entry_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

LeaderboardEntryDto _$LeaderboardEntryDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'rank',
      'userId',
      'displayName',
      'avatarUrl',
      'levelName',
      'points',
    ],
    disallowNullValues: const [
      'rank',
      'userId',
      'displayName',
      'levelName',
      'points',
    ],
  );
  return LeaderboardEntryDto(
    rank: LeaderboardEntryDto._read_rank(json['rank']),
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    levelName: json['levelName'] as String,
    points: LeaderboardEntryDto._read_points(json['points']),
    additionalProperties:
        LeaderboardEntryDto._extras(json, 'additionalProperties') == null
        ? const {}
        : LeaderboardEntryDto._readExtras(
            LeaderboardEntryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$LeaderboardEntryDtoToJson(
  LeaderboardEntryDto instance,
) => <String, dynamic>{
  'rank': ?LeaderboardEntryDto._write_rank(instance.rank),
  'userId': instance.userId,
  'displayName': instance.displayName,
  'avatarUrl': instance.avatarUrl,
  'levelName': instance.levelName,
  'points': ?LeaderboardEntryDto._write_points(instance.points),
};
