// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_my_membership_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfMyMembershipDto _$BaseResponseOfMyMembershipDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfMyMembershipDto(
    payload: json['payload'] == null
        ? null
        : MyMembershipDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfMyMembershipDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfMyMembershipDto._readExtras(
            BaseResponseOfMyMembershipDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfMyMembershipDtoToJson(
  BaseResponseOfMyMembershipDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
