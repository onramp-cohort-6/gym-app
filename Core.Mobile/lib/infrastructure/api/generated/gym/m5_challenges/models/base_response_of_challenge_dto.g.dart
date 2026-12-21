// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_challenge_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfChallengeDto _$BaseResponseOfChallengeDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfChallengeDto(
    payload: json['payload'] == null
        ? null
        : ChallengeDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfChallengeDto._extras(json, 'additionalProperties') == null
        ? const {}
        : BaseResponseOfChallengeDto._readExtras(
            BaseResponseOfChallengeDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfChallengeDtoToJson(
  BaseResponseOfChallengeDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
