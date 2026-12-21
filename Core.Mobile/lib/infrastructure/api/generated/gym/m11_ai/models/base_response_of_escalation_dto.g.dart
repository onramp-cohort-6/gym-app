// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_escalation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfEscalationDto _$BaseResponseOfEscalationDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfEscalationDto(
    payload: json['payload'] == null
        ? null
        : EscalationDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfEscalationDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfEscalationDto._readExtras(
            BaseResponseOfEscalationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfEscalationDtoToJson(
  BaseResponseOfEscalationDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
