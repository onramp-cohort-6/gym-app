// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_list_response_of_buddy_suggestion_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfListResponseOfBuddySuggestionDto
_$BaseResponseOfListResponseOfBuddySuggestionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfListResponseOfBuddySuggestionDto(
    payload: json['payload'] == null
        ? null
        : ListResponseOfBuddySuggestionDto.fromJson(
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
        BaseResponseOfListResponseOfBuddySuggestionDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfListResponseOfBuddySuggestionDto._readExtras(
            BaseResponseOfListResponseOfBuddySuggestionDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfListResponseOfBuddySuggestionDtoToJson(
  BaseResponseOfListResponseOfBuddySuggestionDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
