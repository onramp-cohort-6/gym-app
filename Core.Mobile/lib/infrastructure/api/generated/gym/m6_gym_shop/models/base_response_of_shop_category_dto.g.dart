// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_shop_category_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfShopCategoryDto _$BaseResponseOfShopCategoryDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfShopCategoryDto(
    payload: json['payload'] == null
        ? null
        : ShopCategoryDto.fromJson(json['payload'] as Map<String, dynamic>),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfShopCategoryDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : BaseResponseOfShopCategoryDto._readExtras(
            BaseResponseOfShopCategoryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$BaseResponseOfShopCategoryDtoToJson(
  BaseResponseOfShopCategoryDto instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.toJson(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
