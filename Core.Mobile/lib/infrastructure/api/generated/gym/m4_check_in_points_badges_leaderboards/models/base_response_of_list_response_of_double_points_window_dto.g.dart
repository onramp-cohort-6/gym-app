// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_list_response_of_double_points_window_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfListResponseOfDoublePointsWindowDto
_$BaseResponseOfListResponseOfDoublePointsWindowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfListResponseOfDoublePointsWindowDto(
    payload: json['payload'] == null
        ? null
        : ListResponseOfDoublePointsWindowDto.fromJson(
            json['payload'] as Map<String, dynamic>,
          ),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfListResponseOfDoublePointsWindowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfListResponseOfDoublePointsWindowDto._readExtras(
            BaseResponseOfListResponseOfDoublePointsWindowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfListResponseOfDoublePointsWindowDtoToJson(
  BaseResponseOfListResponseOfDoublePointsWindowDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
