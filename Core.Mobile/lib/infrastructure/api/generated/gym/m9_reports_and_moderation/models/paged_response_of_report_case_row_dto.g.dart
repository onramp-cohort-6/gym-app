// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_report_case_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfReportCaseRowDto _$PagedResponseOfReportCaseRowDtoFromJson(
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
  return PagedResponseOfReportCaseRowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ReportCaseRowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfReportCaseRowDto._read_page(json['page']),
    pageSize: PagedResponseOfReportCaseRowDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfReportCaseRowDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfReportCaseRowDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfReportCaseRowDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfReportCaseRowDto._readExtras(
            PagedResponseOfReportCaseRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfReportCaseRowDtoToJson(
  PagedResponseOfReportCaseRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfReportCaseRowDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfReportCaseRowDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfReportCaseRowDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfReportCaseRowDto._write_totalPages(
    instance.totalPages,
  ),
};
