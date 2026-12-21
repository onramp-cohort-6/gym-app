// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'shop_item_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ShopItemRowDto _$ShopItemRowDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'categoryId',
      'name',
      'photoUrl',
      'price',
      'pointsPrice',
      'isInStock',
      'isActive',
    ],
    disallowNullValues: const [
      'id',
      'categoryId',
      'name',
      'price',
      'isInStock',
      'isActive',
    ],
  );
  return ShopItemRowDto(
    id: json['id'] as String,
    categoryId: json['categoryId'] as String,
    name: json['name'] as String,
    photoUrl: json['photoUrl'] as String?,
    price: json['price'] as num,
    pointsPrice: ShopItemRowDto._read_pointsPrice(json['pointsPrice']),
    isInStock: json['isInStock'] as bool,
    isActive: json['isActive'] as bool,
    additionalProperties:
        ShopItemRowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ShopItemRowDto._readExtras(
            ShopItemRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ShopItemRowDtoToJson(ShopItemRowDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'categoryId': instance.categoryId,
      'name': instance.name,
      'photoUrl': instance.photoUrl,
      'price': instance.price,
      'pointsPrice': ShopItemRowDto._write_pointsPrice(instance.pointsPrice),
      'isInStock': instance.isInStock,
      'isActive': instance.isActive,
    };
