// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_payment_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfPaymentDto _$PagedResponseOfPaymentDtoFromJson(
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
  return PagedResponseOfPaymentDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => PaymentDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfPaymentDto._read_page(json['page']),
    pageSize: PagedResponseOfPaymentDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfPaymentDto._read_totalCount(json['totalCount']),
    totalPages: PagedResponseOfPaymentDto._read_totalPages(json['totalPages']),
    additionalProperties:
        PagedResponseOfPaymentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PagedResponseOfPaymentDto._readExtras(
            PagedResponseOfPaymentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfPaymentDtoToJson(
  PagedResponseOfPaymentDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfPaymentDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfPaymentDto._write_pageSize(instance.pageSize),
  'totalCount': ?PagedResponseOfPaymentDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfPaymentDto._write_totalPages(
    instance.totalPages,
  ),
};
