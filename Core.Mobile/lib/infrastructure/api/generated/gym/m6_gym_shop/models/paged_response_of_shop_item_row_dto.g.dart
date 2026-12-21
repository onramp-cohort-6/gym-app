// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_shop_item_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfShopItemRowDto _$PagedResponseOfShopItemRowDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'items',
      'page',
      'pageSize',
      'totalCount',
      'totalPages',
    ],
    disallowNullValues: const [
      'items',
      'page',
      'pageSize',
      'totalCount',
      'totalPages',
    ],
  );
  return PagedResponseOfShopItemRowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ShopItemRowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfShopItemRowDto._read_page(json['page']),
    pageSize: PagedResponseOfShopItemRowDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfShopItemRowDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfShopItemRowDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfShopItemRowDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfShopItemRowDto._readExtras(
            PagedResponseOfShopItemRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfShopItemRowDtoToJson(
  PagedResponseOfShopItemRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfShopItemRowDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfShopItemRowDto._write_pageSize(instance.pageSize),
  'totalCount': ?PagedResponseOfShopItemRowDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfShopItemRowDto._write_totalPages(
    instance.totalPages,
  ),
};
