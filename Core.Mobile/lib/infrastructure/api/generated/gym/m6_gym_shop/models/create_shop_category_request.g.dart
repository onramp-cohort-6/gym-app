// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_shop_category_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateShopCategoryRequest _$CreateShopCategoryRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['name', 'sortOrder'],
    disallowNullValues: const ['name', 'sortOrder'],
  );
  return CreateShopCategoryRequest(
    name: json['name'] as String,
    sortOrder: CreateShopCategoryRequest._read_sortOrder(json['sortOrder']),
    additionalProperties:
        CreateShopCategoryRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateShopCategoryRequest._readExtras(
            CreateShopCategoryRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateShopCategoryRequestToJson(
  CreateShopCategoryRequest instance,
) => <String, dynamic>{
  'name': instance.name,
  'sortOrder': ?CreateShopCategoryRequest._write_sortOrder(instance.sortOrder),
};
