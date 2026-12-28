// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_join_gym_result.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfJoinGymResult _$BaseResponseOfJoinGymResultFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfJoinGymResult(
    payload: json['payload'] == null
        ? null
        : JoinGymResult.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfJoinGymResult._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfJoinGymResult._readExtras(
            BaseResponseOfJoinGymResult._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfJoinGymResultToJson(
  BaseResponseOfJoinGymResult instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
