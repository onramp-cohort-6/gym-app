// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_comeback_case_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfComebackCaseDto _$PagedResponseOfComebackCaseDtoFromJson(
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
  return PagedResponseOfComebackCaseDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ComebackCaseDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfComebackCaseDto._read_page(json['page']),
    pageSize: PagedResponseOfComebackCaseDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfComebackCaseDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfComebackCaseDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfComebackCaseDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfComebackCaseDto._readExtras(
            PagedResponseOfComebackCaseDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfComebackCaseDtoToJson(
  PagedResponseOfComebackCaseDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfComebackCaseDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfComebackCaseDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfComebackCaseDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfComebackCaseDto._write_totalPages(
    instance.totalPages,
  ),
};
