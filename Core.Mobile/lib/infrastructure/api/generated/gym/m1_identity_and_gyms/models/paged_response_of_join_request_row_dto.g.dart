// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_join_request_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfJoinRequestRowDto _$PagedResponseOfJoinRequestRowDtoFromJson(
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
  return PagedResponseOfJoinRequestRowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => JoinRequestRowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfJoinRequestRowDto._read_page(json['page']),
    pageSize: PagedResponseOfJoinRequestRowDto._read_pageSize(json['pageSize']),
    totalCount: PagedResponseOfJoinRequestRowDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfJoinRequestRowDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfJoinRequestRowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : PagedResponseOfJoinRequestRowDto._readExtras(
            PagedResponseOfJoinRequestRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfJoinRequestRowDtoToJson(
  PagedResponseOfJoinRequestRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfJoinRequestRowDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfJoinRequestRowDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfJoinRequestRowDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfJoinRequestRowDto._write_totalPages(
    instance.totalPages,
  ),
};
