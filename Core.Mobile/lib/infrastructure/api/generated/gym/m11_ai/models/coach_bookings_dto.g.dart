// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'coach_bookings_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CoachBookingsDto _$CoachBookingsDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['results'],
    disallowNullValues: const ['results'],
  );
  return CoachBookingsDto(
    results: (json['results'] as List<dynamic>)
        .map((e) => CoachBookingResultDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        CoachBookingsDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CoachBookingsDto._readExtras(
            CoachBookingsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CoachBookingsDtoToJson(CoachBookingsDto instance) =>
    <String, dynamic>{
      'results': instance.results.map((e) => e.toJson()).toList(),
    };
