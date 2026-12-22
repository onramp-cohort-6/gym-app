// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'citation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CitationDto _$CitationDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'rank',
      'documentId',
      'title',
      'sourceType',
      'snippet',
    ],
    disallowNullValues: const [
      'rank',
      'documentId',
      'title',
      'sourceType',
      'snippet',
    ],
  );
  return CitationDto(
    rank: CitationDto._read_rank(json['rank']),
    documentId: json['documentId'] as String,
    title: json['title'] as String,
    sourceType: CitationDto._read_sourceType(json['sourceType']),
    snippet: json['snippet'] as String,
    additionalProperties:
        CitationDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CitationDto._readExtras(
            CitationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CitationDtoToJson(CitationDto instance) =>
    <String, dynamic>{
      'rank': ?CitationDto._write_rank(instance.rank),
      'documentId': instance.documentId,
      'title': instance.title,
      'sourceType': ?CitationDto._write_sourceType(instance.sourceType),
      'snippet': instance.snippet,
    };
