// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_moderated_content_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfModeratedContentDto _$PagedResponseOfModeratedContentDtoFromJson(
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
  return PagedResponseOfModeratedContentDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => ModeratedContentDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfModeratedContentDto._read_page(json['page']),
    pageSize: PagedResponseOfModeratedContentDto._read_pageSize(
      json['pageSize'],
    ),
    totalCount: PagedResponseOfModeratedContentDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfModeratedContentDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfModeratedContentDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : PagedResponseOfModeratedContentDto._readExtras(
            PagedResponseOfModeratedContentDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfModeratedContentDtoToJson(
  PagedResponseOfModeratedContentDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfModeratedContentDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfModeratedContentDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfModeratedContentDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfModeratedContentDto._write_totalPages(
    instance.totalPages,
  ),
};
