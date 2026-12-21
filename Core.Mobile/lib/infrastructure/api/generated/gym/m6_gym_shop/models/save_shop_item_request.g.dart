// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'save_shop_item_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SaveShopItemRequest _$SaveShopItemRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'categoryId',
      'name',
      'description',
      'mediaAssetId',
      'price',
      'pointsPrice',
      'trackStock',
      'stockQuantity',
      'maxPerReservation',
      'reservationValidHours',
      'memberMayCancel',
      'isActive',
    ],
    disallowNullValues: const [
      'categoryId',
      'name',
      'price',
      'trackStock',
      'maxPerReservation',
      'reservationValidHours',
      'memberMayCancel',
      'isActive',
    ],
  );
  return SaveShopItemRequest(
    categoryId: json['categoryId'] as String,
    name: json['name'] as String,
    description: json['description'] as String?,
    mediaAssetId: json['mediaAssetId'] as String?,
    price: json['price'] as num,
    pointsPrice: SaveShopItemRequest._read_pointsPrice(json['pointsPrice']),
    trackStock: json['trackStock'] as bool,
    stockQuantity: SaveShopItemRequest._read_stockQuantity(
      json['stockQuantity'],
    ),
    maxPerReservation: SaveShopItemRequest._read_maxPerReservation(
      json['maxPerReservation'],
    ),
    reservationValidHours: SaveShopItemRequest._read_reservationValidHours(
      json['reservationValidHours'],
    ),
    memberMayCancel: json['memberMayCancel'] as bool,
    isActive: json['isActive'] as bool,
    additionalProperties:
        SaveShopItemRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : SaveShopItemRequest._readExtras(
            SaveShopItemRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SaveShopItemRequestToJson(
  SaveShopItemRequest instance,
) => <String, dynamic>{
  'categoryId': instance.categoryId,
  'name': instance.name,
  'description': instance.description,
  'mediaAssetId': instance.mediaAssetId,
  'price': instance.price,
  'pointsPrice': SaveShopItemRequest._write_pointsPrice(instance.pointsPrice),
  'trackStock': instance.trackStock,
  'stockQuantity': SaveShopItemRequest._write_stockQuantity(
    instance.stockQuantity,
  ),
  'maxPerReservation': ?SaveShopItemRequest._write_maxPerReservation(
    instance.maxPerReservation,
  ),
  'reservationValidHours': ?SaveShopItemRequest._write_reservationValidHours(
    instance.reservationValidHours,
  ),
  'memberMayCancel': instance.memberMayCancel,
  'isActive': instance.isActive,
};
