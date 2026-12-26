// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_staff_session_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfStaffSessionDto _$BaseResponseOfStaffSessionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfStaffSessionDto(
    payload: json['payload'] == null
        ? null
        : StaffSessionDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfStaffSessionDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfStaffSessionDto._readExtras(
            BaseResponseOfStaffSessionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfStaffSessionDtoToJson(
  BaseResponseOfStaffSessionDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
