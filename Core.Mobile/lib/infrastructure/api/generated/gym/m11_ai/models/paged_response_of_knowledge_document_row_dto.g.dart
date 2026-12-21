// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'paged_response_of_knowledge_document_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PagedResponseOfKnowledgeDocumentRowDto
_$PagedResponseOfKnowledgeDocumentRowDtoFromJson(Map<String, dynamic> json) {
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
  return PagedResponseOfKnowledgeDocumentRowDto(
    items: (json['items'] as List<dynamic>)
        .map((e) => KnowledgeDocumentRowDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    page: PagedResponseOfKnowledgeDocumentRowDto._read_page(json['page']),
    pageSize: PagedResponseOfKnowledgeDocumentRowDto._read_pageSize(
      json['pageSize'],
    ),
    totalCount: PagedResponseOfKnowledgeDocumentRowDto._read_totalCount(
      json['totalCount'],
    ),
    totalPages: PagedResponseOfKnowledgeDocumentRowDto._read_totalPages(
      json['totalPages'],
    ),
    additionalProperties:
        PagedResponseOfKnowledgeDocumentRowDto._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : PagedResponseOfKnowledgeDocumentRowDto._readExtras(
            PagedResponseOfKnowledgeDocumentRowDto._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$PagedResponseOfKnowledgeDocumentRowDtoToJson(
  PagedResponseOfKnowledgeDocumentRowDto instance,
) => <String, dynamic>{
  'items': instance.items.map((e) => e.toJson()).toList(),
  'page': ?PagedResponseOfKnowledgeDocumentRowDto._write_page(instance.page),
  'pageSize': ?PagedResponseOfKnowledgeDocumentRowDto._write_pageSize(
    instance.pageSize,
  ),
  'totalCount': ?PagedResponseOfKnowledgeDocumentRowDto._write_totalCount(
    instance.totalCount,
  ),
  'totalPages': ?PagedResponseOfKnowledgeDocumentRowDto._write_totalPages(
    instance.totalPages,
  ),
};
