// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_leaderboard_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfLeaderboardDto _$BaseResponseOfLeaderboardDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfLeaderboardDto(
    payload: json['payload'] == null
        ? null
        : LeaderboardDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfLeaderboardDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfLeaderboardDto._readExtras(
            BaseResponseOfLeaderboardDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfLeaderboardDtoToJson(
  BaseResponseOfLeaderboardDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
