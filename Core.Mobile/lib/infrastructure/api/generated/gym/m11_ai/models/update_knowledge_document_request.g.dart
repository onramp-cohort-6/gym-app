// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_knowledge_document_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdateKnowledgeDocumentRequest _$UpdateKnowledgeDocumentRequestFromJson(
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
  return UpdateKnowledgeDocumentRequest(
    title: json['title'] as String,
    sourceType: UpdateKnowledgeDocumentRequest._read_sourceType(
      json['sourceType'],
    ),
    language: json['language'] as String,
    content: json['content'] as String?,
    mediaAssetId: json['mediaAssetId'] as String?,
    additionalProperties:
        UpdateKnowledgeDocumentRequest._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : UpdateKnowledgeDocumentRequest._readExtras(
            UpdateKnowledgeDocumentRequest._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic> _$UpdateKnowledgeDocumentRequestToJson(
  UpdateKnowledgeDocumentRequest instance,
) => <String, dynamic>{
  'title': instance.title,
  'sourceType': ?UpdateKnowledgeDocumentRequest._write_sourceType(
    instance.sourceType,
  ),
  'language': instance.language,
  'content': instance.content,
  'mediaAssetId': instance.mediaAssetId,
};
