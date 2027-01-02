// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_coach_plan_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateCoachPlanRequest _$CreateCoachPlanRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['goal', 'experienceLevel', 'preferredTimes', 'notes'],
    disallowNullValues: const ['goal', 'experienceLevel', 'preferredTimes'],
  );
  return CreateCoachPlanRequest(
    goal: json['goal'] as String,
    experienceLevel: CreateCoachPlanRequest._read_experienceLevel(
      json['experienceLevel'],
    ),
    preferredTimes: (json['preferredTimes'] as List<dynamic>)
        .map((e) => PreferredTimeSlot.fromJson(e as Map<String, dynamic>))
        .toList(),
    notes: json['notes'] as String?,
    additionalProperties:
        CreateCoachPlanRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateCoachPlanRequest._readExtras(
            CreateCoachPlanRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateCoachPlanRequestToJson(
  CreateCoachPlanRequest instance,
) => <String, dynamic>{
  'goal': instance.goal,
  'experienceLevel': ?CreateCoachPlanRequest._write_experienceLevel(
    instance.experienceLevel,
  ),
  'preferredTimes': instance.preferredTimes.map((e) => e.toJson()).toList(),
  'notes': instance.notes,
};
