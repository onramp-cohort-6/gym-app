// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_i_read_only_list_of_session_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfIReadOnlyListOfSessionResponse
_$BaseResponseOfIReadOnlyListOfSessionResponseFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfIReadOnlyListOfSessionResponse(
    payload: (json['payload'] as List<dynamic>?)
        ?.map((e) => SessionResponse.fromJson(e as Map<String, dynamic>))
        .toList(),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfIReadOnlyListOfSessionResponse._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfIReadOnlyListOfSessionResponse._readExtras(
            BaseResponseOfIReadOnlyListOfSessionResponse._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfIReadOnlyListOfSessionResponseToJson(
  BaseResponseOfIReadOnlyListOfSessionResponse instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.map((e) => e.toJson()).toList(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
