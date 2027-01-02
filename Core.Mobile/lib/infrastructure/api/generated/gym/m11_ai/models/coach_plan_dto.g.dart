// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'coach_plan_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CoachPlanDto _$CoachPlanDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'status',
      'goal',
      'summary',
      'disclaimer',
      'items',
    ],
    disallowNullValues: const [
      'id',
      'status',
      'goal',
      'summary',
      'disclaimer',
      'items',
    ],
  );
  return CoachPlanDto(
    id: json['id'] as String,
    status: CoachPlanDto._read_status(json['status']),
    goal: json['goal'] as String,
    summary: json['summary'] as String,
    disclaimer: json['disclaimer'] as String,
    items: (json['items'] as List<dynamic>)
        .map((e) => CoachPlanItemDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        CoachPlanDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CoachPlanDto._readExtras(
            CoachPlanDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CoachPlanDtoToJson(CoachPlanDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?CoachPlanDto._write_status(instance.status),
      'goal': instance.goal,
      'summary': instance.summary,
      'disclaimer': instance.disclaimer,
      'items': instance.items.map((e) => e.toJson()).toList(),
    };
