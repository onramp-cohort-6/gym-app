// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_knowledge_document_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateKnowledgeDocumentRequest _$CreateKnowledgeDocumentRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'title',
      'sourceType',
      'language',
      'content',
      'mediaAssetId',
    ],
    disallowNullValues: const ['title', 'sourceType', 'language'],
  );
  return CreateKnowledgeDocumentRequest(
    title: json['title'] as String,
    sourceType: CreateKnowledgeDocumentRequest._read_sourceType(
      json['sourceType'],
    ),
    language: json['language'] as String,
    content: json['content'] as String?,
    mediaAssetId: json['mediaAssetId'] as String?,
    additionalProperties:
        CreateKnowledgeDocumentRequest._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : CreateKnowledgeDocumentRequest._readExtras(
            CreateKnowledgeDocumentRequest._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$CreateKnowledgeDocumentRequestToJson(
  CreateKnowledgeDocumentRequest instance,
) => <String, dynamic>{
  'title': instance.title,
  'sourceType': ?CreateKnowledgeDocumentRequest._write_sourceType(
    instance.sourceType,
  ),
  'language': instance.language,
  'content': instance.content,
  'mediaAssetId': instance.mediaAssetId,
};
