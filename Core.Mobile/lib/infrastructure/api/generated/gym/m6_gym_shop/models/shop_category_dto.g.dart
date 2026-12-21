// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'shop_category_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ShopCategoryDto _$ShopCategoryDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'name', 'sortOrder', 'isActive'],
    disallowNullValues: const ['id', 'name'],
  );
  return ShopCategoryDto(
    id: json['id'] as String,
    name: json['name'] as String,
    sortOrder: ShopCategoryDto._read_sortOrder(json['sortOrder']),
    isActive: json['isActive'] as bool?,
    additionalProperties:
        ShopCategoryDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ShopCategoryDto._readExtras(
            ShopCategoryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ShopCategoryDtoToJson(ShopCategoryDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'name': instance.name,
      'sortOrder': ShopCategoryDto._write_sortOrder(instance.sortOrder),
      'isActive': instance.isActive,
    };
