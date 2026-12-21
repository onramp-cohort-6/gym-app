// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_member_points_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfMemberPointsDto _$BaseResponseOfMemberPointsDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfMemberPointsDto(
    payload: json['payload'] == null
        ? null
        : MemberPointsDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfMemberPointsDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfMemberPointsDto._readExtras(
            BaseResponseOfMemberPointsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfMemberPointsDtoToJson(
  BaseResponseOfMemberPointsDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
