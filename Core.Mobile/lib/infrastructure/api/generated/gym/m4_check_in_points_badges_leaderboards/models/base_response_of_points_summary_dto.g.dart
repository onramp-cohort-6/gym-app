// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_points_summary_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfPointsSummaryDto _$BaseResponseOfPointsSummaryDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfPointsSummaryDto(
    payload: json['payload'] == null
        ? null
        : PointsSummaryDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfPointsSummaryDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfPointsSummaryDto._readExtras(
            BaseResponseOfPointsSummaryDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfPointsSummaryDtoToJson(
  BaseResponseOfPointsSummaryDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
