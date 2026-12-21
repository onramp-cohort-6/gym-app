// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_escalation_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfEscalationRowDto _$PagedResponseOfEscalationRowDtoFromJson(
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
  return PagedResponseOfEscalationRowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => EscalationRowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfEscalationRowDto._read_page(json['page']),
    pageSize: PagedResponseOfEscalationRowDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfEscalationRowDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfEscalationRowDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfEscalationRowDto._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : PagedResponseOfEscalationRowDto._readExtras(
            PagedResponseOfEscalationRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfEscalationRowDtoToJson(
  PagedResponseOfEscalationRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfEscalationRowDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfEscalationRowDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfEscalationRowDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfEscalationRowDto._write_totalPages(
    instance.totalPages,
  ),
};
