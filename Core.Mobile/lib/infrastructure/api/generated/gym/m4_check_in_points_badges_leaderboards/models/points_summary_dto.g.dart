// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'points_summary_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PointsSummaryDto _$PointsSummaryDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'balance',
      'lifetimePoints',
      'level',
      'nextLevel',
      'pointsToNextLevel',
      'streakWeeks',
      'bestStreakWeeks',
      'weekVisits',
      'weekTarget',
      'weekDays',
      'weekBonuses',
      'activeDoubleWindow',
    ],
    disallowNullValues: const [
      'balance',
      'lifetimePoints',
      'level',
      'streakWeeks',
      'bestStreakWeeks',
      'weekVisits',
      'weekTarget',
      'weekDays',
      'weekBonuses',
    ],
  );
  return PointsSummaryDto(
    balance: PointsSummaryDto._read_balance(json['balance']),
    lifetimePoints: PointsSummaryDto._read_lifetimePoints(
      json['lifetimePoints'],
    ),
    level: LevelDto.fromJson(json['level'] as Map<String, dynamic>),
    nextLevel: json['nextLevel'] == null
        ? null
        : LevelDto.fromJson(json['nextLevel'] as Map<String, dynamic>),
    pointsToNextLevel: PointsSummaryDto._read_pointsToNextLevel(
      json['pointsToNextLevel'],
    ),
    streakWeeks: PointsSummaryDto._read_streakWeeks(json['streakWeeks']),
    bestStreakWeeks: PointsSummaryDto._read_bestStreakWeeks(
      json['bestStreakWeeks'],
    ),
    weekVisits: PointsSummaryDto._read_weekVisits(json['weekVisits']),
    weekTarget: PointsSummaryDto._read_weekTarget(json['weekTarget']),
    weekDays: (json['weekDays'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    weekBonuses: (json['weekBonuses'] as List<dynamic>)
        .map((e) => WeekBonusDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    activeDoubleWindow: json['activeDoubleWindow'] == null
        ? null
        : ActiveDoubleWindowDto.fromJson(
            json['activeDoubleWindow'] as Map<String, dynamic>,
          ),
    additionalProperties:
        PointsSummaryDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PointsSummaryDto._readExtras(
            PointsSummaryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PointsSummaryDtoToJson(PointsSummaryDto instance) =>
    <String, dynamic>{
      'balance': ?PointsSummaryDto._write_balance(instance.balance),
      'lifetimePoints': ?PointsSummaryDto._write_lifetimePoints(
        instance.lifetimePoints,
      ),
      'level': instance.level.toJson(),
      'nextLevel': instance.nextLevel?.toJson(),
      'pointsToNextLevel': PointsSummaryDto._write_pointsToNextLevel(
        instance.pointsToNextLevel,
      ),
      'streakWeeks': ?PointsSummaryDto._write_streakWeeks(instance.streakWeeks),
      'bestStreakWeeks': ?PointsSummaryDto._write_bestStreakWeeks(
        instance.bestStreakWeeks,
      ),
      'weekVisits': ?PointsSummaryDto._write_weekVisits(instance.weekVisits),
      'weekTarget': ?PointsSummaryDto._write_weekTarget(instance.weekTarget),
      'weekDays': instance.weekDays,
      'weekBonuses': instance.weekBonuses.map((e) => e.toJson()).toList(),
      'activeDoubleWindow': instance.activeDoubleWindow?.toJson(),
    };
