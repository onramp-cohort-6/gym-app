// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'list_response_of_shop_category_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ListResponseOfShopCategoryDto _$ListResponseOfShopCategoryDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['items'],
    disallowNullValues: const ['items'],
  );
  return ListResponseOfShopCategoryDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ShopCategoryDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        ListResponseOfShopCategoryDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ListResponseOfShopCategoryDto._readExtras(
            ListResponseOfShopCategoryDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ListResponseOfShopCategoryDtoToJson(
  ListResponseOfShopCategoryDto instance,
) => <String, dynamic>{'items': instance.items.map((e) => e.toJson()).toList()};
