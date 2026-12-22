// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_leave_gym_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfLeaveGymDto _$BaseResponseOfLeaveGymDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfLeaveGymDto(
    payload: json['payload'] == null
        ? null
        : LeaveGymDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfLeaveGymDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfLeaveGymDto._readExtras(
            BaseResponseOfLeaveGymDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfLeaveGymDtoToJson(
  BaseResponseOfLeaveGymDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
