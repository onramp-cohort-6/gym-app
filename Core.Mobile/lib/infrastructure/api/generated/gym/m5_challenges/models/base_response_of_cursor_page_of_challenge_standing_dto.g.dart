// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_cursor_page_of_challenge_standing_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCursorPageOfChallengeStandingDto
_$BaseResponseOfCursorPageOfChallengeStandingDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCursorPageOfChallengeStandingDto(
    payload: json['payload'] == null
        ? null
        : CursorPageOfChallengeStandingDto.fromJson(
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
        BaseResponseOfCursorPageOfChallengeStandingDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfCursorPageOfChallengeStandingDto._readExtras(
            BaseResponseOfCursorPageOfChallengeStandingDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCursorPageOfChallengeStandingDtoToJson(
  BaseResponseOfCursorPageOfChallengeStandingDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
