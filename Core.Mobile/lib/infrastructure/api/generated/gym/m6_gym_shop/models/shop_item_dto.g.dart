// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'shop_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ShopItemDto _$ShopItemDtoFromJson(Map<String, dynamic> json) {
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
      'description',
      'availableQuantity',
      'maxPerReservation',
      'reservationValidHours',
      'memberMayCancel',
      'mediaAssetId',
      'trackStock',
      'stockQuantity',
    ],
    disallowNullValues: const [
      'id',
      'categoryId',
      'name',
      'price',
      'isInStock',
      'isActive',
      'maxPerReservation',
      'reservationValidHours',
      'memberMayCancel',
      'trackStock',
    ],
  );
  return ShopItemDto(
    id: json['id'] as String,
    categoryId: json['categoryId'] as String,
    name: json['name'] as String,
    photoUrl: json['photoUrl'] as String?,
    price: json['price'] as num,
    pointsPrice: ShopItemDto._read_pointsPrice(json['pointsPrice']),
    isInStock: json['isInStock'] as bool,
    isActive: json['isActive'] as bool,
    description: json['description'] as String?,
    availableQuantity: ShopItemDto._read_availableQuantity(
      json['availableQuantity'],
    ),
    maxPerReservation: ShopItemDto._read_maxPerReservation(
      json['maxPerReservation'],
    ),
    reservationValidHours: ShopItemDto._read_reservationValidHours(
      json['reservationValidHours'],
    ),
    memberMayCancel: json['memberMayCancel'] as bool,
    mediaAssetId: json['mediaAssetId'] as String?,
    trackStock: json['trackStock'] as bool,
    stockQuantity: ShopItemDto._read_stockQuantity(json['stockQuantity']),
    additionalProperties:
        ShopItemDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ShopItemDto._readExtras(
            ShopItemDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ShopItemDtoToJson(ShopItemDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'categoryId': instance.categoryId,
      'name': instance.name,
      'photoUrl': instance.photoUrl,
      'price': instance.price,
      'pointsPrice': ShopItemDto._write_pointsPrice(instance.pointsPrice),
      'isInStock': instance.isInStock,
      'isActive': instance.isActive,
      'description': instance.description,
      'availableQuantity': ShopItemDto._write_availableQuantity(
        instance.availableQuantity,
      ),
      'maxPerReservation': ?ShopItemDto._write_maxPerReservation(
        instance.maxPerReservation,
      ),
      'reservationValidHours': ?ShopItemDto._write_reservationValidHours(
        instance.reservationValidHours,
      ),
      'memberMayCancel': instance.memberMayCancel,
      'mediaAssetId': instance.mediaAssetId,
      'trackStock': instance.trackStock,
      'stockQuantity': ShopItemDto._write_stockQuantity(instance.stockQuantity),
    };
