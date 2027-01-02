// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_coach_bookings_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateCoachBookingsRequest _$CreateCoachBookingsRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['itemIds'],
    disallowNullValues: const ['itemIds'],
  );
  return CreateCoachBookingsRequest(
    itemIds: (json['itemIds'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    additionalProperties:
        CreateCoachBookingsRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateCoachBookingsRequest._readExtras(
            CreateCoachBookingsRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateCoachBookingsRequestToJson(
  CreateCoachBookingsRequest instance,
) => <String, dynamic>{'itemIds': instance.itemIds};
