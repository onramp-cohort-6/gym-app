// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_notification_page_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfNotificationPageResponse
_$BaseResponseOfNotificationPageResponseFromJson(Map<String, dynamic> json) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfNotificationPageResponse(
    payload: json['payload'] == null
        ? null
        : NotificationPageResponse.fromJson(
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
        BaseResponseOfNotificationPageResponse._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfNotificationPageResponse._readExtras(
            BaseResponseOfNotificationPageResponse._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfNotificationPageResponseToJson(
  BaseResponseOfNotificationPageResponse instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
