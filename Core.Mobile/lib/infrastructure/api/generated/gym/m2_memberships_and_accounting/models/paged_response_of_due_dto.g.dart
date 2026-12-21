// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_due_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfDueDto _$PagedResponseOfDueDtoFromJson(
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
  return PagedResponseOfDueDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => DueDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfDueDto._read_page(json['page']),
    pageSize: PagedResponseOfDueDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfDueDto._read_totalCount(json['totalCount']),
    totalPages: PagedResponseOfDueDto._read_totalPages(json['totalPages']),
    additionalProperties:
        PagedResponseOfDueDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PagedResponseOfDueDto._readExtras(
            PagedResponseOfDueDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfDueDtoToJson(
  PagedResponseOfDueDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfDueDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfDueDto._write_pageSize(instance.pageSize),
  'totalCount': ?PagedResponseOfDueDto._write_totalCount(instance.totalCount),
  'totalPages': ?PagedResponseOfDueDto._write_totalPages(instance.totalPages),
};
