// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_subscription_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfSubscriptionDto _$PagedResponseOfSubscriptionDtoFromJson(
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
  return PagedResponseOfSubscriptionDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => SubscriptionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfSubscriptionDto._read_page(json['page']),
    pageSize: PagedResponseOfSubscriptionDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfSubscriptionDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfSubscriptionDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfSubscriptionDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfSubscriptionDto._readExtras(
            PagedResponseOfSubscriptionDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfSubscriptionDtoToJson(
  PagedResponseOfSubscriptionDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfSubscriptionDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfSubscriptionDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfSubscriptionDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfSubscriptionDto._write_totalPages(
    instance.totalPages,
  ),
};
