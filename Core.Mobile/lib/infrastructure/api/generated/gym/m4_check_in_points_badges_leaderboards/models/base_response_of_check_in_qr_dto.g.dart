// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_check_in_qr_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCheckInQrDto _$BaseResponseOfCheckInQrDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCheckInQrDto(
    payload: json['payload'] == null
        ? null
        : CheckInQrDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfCheckInQrDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfCheckInQrDto._readExtras(
            BaseResponseOfCheckInQrDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCheckInQrDtoToJson(
  BaseResponseOfCheckInQrDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
