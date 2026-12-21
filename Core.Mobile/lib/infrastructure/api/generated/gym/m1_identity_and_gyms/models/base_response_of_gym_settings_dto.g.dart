// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_gym_settings_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfGymSettingsDto _$BaseResponseOfGymSettingsDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfGymSettingsDto(
    payload: json['payload'] == null
        ? null
        : GymSettingsDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfGymSettingsDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfGymSettingsDto._readExtras(
            BaseResponseOfGymSettingsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfGymSettingsDtoToJson(
  BaseResponseOfGymSettingsDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
