// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_shop_category_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdateShopCategoryRequest _$UpdateShopCategoryRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['name', 'sortOrder', 'isActive'],
    disallowNullValues: const ['name', 'sortOrder', 'isActive'],
  );
  return UpdateShopCategoryRequest(
    name: json['name'] as String,
    sortOrder: UpdateShopCategoryRequest._read_sortOrder(json['sortOrder']),
    isActive: json['isActive'] as bool,
    additionalProperties:
        UpdateShopCategoryRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : UpdateShopCategoryRequest._readExtras(
            UpdateShopCategoryRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdateShopCategoryRequestToJson(
  UpdateShopCategoryRequest instance,
) => <String, dynamic>{
  'name': instance.name,
  'sortOrder': ?UpdateShopCategoryRequest._write_sortOrder(instance.sortOrder),
  'isActive': instance.isActive,
};
