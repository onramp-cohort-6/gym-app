// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'coach_plan_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CoachPlanItemDto _$CoachPlanItemDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'title',
      'note',
      'serviceId',
      'sessionId',
      'startsAt',
      'coachName',
      'price',
      'requiresApproval',
    ],
    disallowNullValues: const [
      'id',
      'title',
      'note',
      'serviceId',
      'sessionId',
      'startsAt',
      'requiresApproval',
    ],
  );
  return CoachPlanItemDto(
    id: json['id'] as String,
    title: json['title'] as String,
    note: json['note'] as String,
    serviceId: json['serviceId'] as String,
    sessionId: json['sessionId'] as String,
    startsAt: json['startsAt'] as String,
    coachName: json['coachName'] as String?,
    price: json['price'] as num?,
    requiresApproval: json['requiresApproval'] as bool,
    additionalProperties:
        CoachPlanItemDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CoachPlanItemDto._readExtras(
            CoachPlanItemDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CoachPlanItemDtoToJson(CoachPlanItemDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'title': instance.title,
      'note': instance.note,
      'serviceId': instance.serviceId,
      'sessionId': instance.sessionId,
      'startsAt': instance.startsAt,
      'coachName': instance.coachName,
      'price': instance.price,
      'requiresApproval': instance.requiresApproval,
    };
