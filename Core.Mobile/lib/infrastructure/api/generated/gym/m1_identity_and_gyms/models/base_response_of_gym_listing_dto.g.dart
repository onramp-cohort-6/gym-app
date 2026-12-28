// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_gym_listing_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfGymListingDto _$BaseResponseOfGymListingDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfGymListingDto(
    payload: json['payload'] == null
        ? null
        : GymListingDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfGymListingDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfGymListingDto._readExtras(
            BaseResponseOfGymListingDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfGymListingDtoToJson(
  BaseResponseOfGymListingDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
