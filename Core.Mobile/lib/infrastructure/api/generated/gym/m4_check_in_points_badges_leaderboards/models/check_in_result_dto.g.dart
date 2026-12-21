// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'check_in_result_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CheckInResultDto _$CheckInResultDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'checkedInAt',
      'localDate',
      'pointsEarned',
      'breakdown',
      'balance',
      'weekVisits',
      'weekTarget',
      'streakWeeks',
      'newBadges',
    ],
    disallowNullValues: const [
      'id',
      'checkedInAt',
      'localDate',
      'pointsEarned',
      'breakdown',
      'balance',
      'weekVisits',
      'weekTarget',
      'streakWeeks',
      'newBadges',
    ],
  );
  return CheckInResultDto(
    id: json['id'] as String,
    checkedInAt: json['checkedInAt'] as String,
    localDate: json['localDate'] as String,
    pointsEarned: CheckInResultDto._read_pointsEarned(json['pointsEarned']),
    breakdown: (json['breakdown'] as List<dynamic>)
        .map((e) => PointsLineDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    balance: CheckInResultDto._read_balance(json['balance']),
    weekVisits: CheckInResultDto._read_weekVisits(json['weekVisits']),
    weekTarget: CheckInResultDto._read_weekTarget(json['weekTarget']),
    streakWeeks: CheckInResultDto._read_streakWeeks(json['streakWeeks']),
    newBadges: (json['newBadges'] as List<dynamic>)
        .map((e) => EarnedBadgeDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        CheckInResultDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CheckInResultDto._readExtras(
            CheckInResultDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CheckInResultDtoToJson(
  CheckInResultDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'checkedInAt': instance.checkedInAt,
  'localDate': instance.localDate,
  'pointsEarned': ?CheckInResultDto._write_pointsEarned(instance.pointsEarned),
  'breakdown': instance.breakdown.map((e) => e.toJson()).toList(),
  'balance': ?CheckInResultDto._write_balance(instance.balance),
  'weekVisits': ?CheckInResultDto._write_weekVisits(instance.weekVisits),
  'weekTarget': ?CheckInResultDto._write_weekTarget(instance.weekTarget),
  'streakWeeks': ?CheckInResultDto._write_streakWeeks(instance.streakWeeks),
  'newBadges': instance.newBadges.map((e) => e.toJson()).toList(),
};
