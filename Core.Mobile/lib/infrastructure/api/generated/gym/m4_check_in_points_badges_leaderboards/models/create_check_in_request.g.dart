// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_check_in_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateCheckInRequest _$CreateCheckInRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['qrToken', 'latitude', 'longitude'],
    disallowNullValues: const ['qrToken'],
  );
  return CreateCheckInRequest(
    qrToken: json['qrToken'] as String,
    latitude: json['latitude'] as num?,
    longitude: json['longitude'] as num?,
    additionalProperties:
        CreateCheckInRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateCheckInRequest._readExtras(
            CreateCheckInRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateCheckInRequestToJson(
  CreateCheckInRequest instance,
) => <String, dynamic>{
  'qrToken': instance.qrToken,
  'latitude': instance.latitude,
  'longitude': instance.longitude,
};
