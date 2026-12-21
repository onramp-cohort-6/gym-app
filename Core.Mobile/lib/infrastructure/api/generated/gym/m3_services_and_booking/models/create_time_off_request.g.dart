// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_time_off_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateTimeOffRequest _$CreateTimeOffRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['startsAt', 'endsAt', 'reason'],
    disallowNullValues: const ['startsAt', 'endsAt'],
  );
  return CreateTimeOffRequest(
    startsAt: json['startsAt'] as String,
    endsAt: json['endsAt'] as String,
    reason: json['reason'] as String?,
    additionalProperties:
        CreateTimeOffRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateTimeOffRequest._readExtras(
            CreateTimeOffRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateTimeOffRequestToJson(
  CreateTimeOffRequest instance,
) => <String, dynamic>{
  'startsAt': instance.startsAt,
  'endsAt': instance.endsAt,
  'reason': instance.reason,
};
