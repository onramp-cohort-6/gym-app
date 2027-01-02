// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'coach_plan_state_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CoachPlanStateDto _$CoachPlanStateDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status'],
    disallowNullValues: const ['id', 'status'],
  );
  return CoachPlanStateDto(
    id: json['id'] as String,
    status: CoachPlanStateDto._read_status(json['status']),
    additionalProperties:
        CoachPlanStateDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CoachPlanStateDto._readExtras(
            CoachPlanStateDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CoachPlanStateDtoToJson(CoachPlanStateDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?CoachPlanStateDto._write_status(instance.status),
    };
