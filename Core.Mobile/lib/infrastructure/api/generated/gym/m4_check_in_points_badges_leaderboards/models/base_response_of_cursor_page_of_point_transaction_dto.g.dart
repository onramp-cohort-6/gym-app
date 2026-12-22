// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_cursor_page_of_point_transaction_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfCursorPageOfPointTransactionDto
_$BaseResponseOfCursorPageOfPointTransactionDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfCursorPageOfPointTransactionDto(
    payload: json['payload'] == null
        ? null
        : CursorPageOfPointTransactionDto.fromJson(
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
        BaseResponseOfCursorPageOfPointTransactionDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfCursorPageOfPointTransactionDto._readExtras(
            BaseResponseOfCursorPageOfPointTransactionDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfCursorPageOfPointTransactionDtoToJson(
  BaseResponseOfCursorPageOfPointTransactionDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
