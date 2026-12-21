// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'moderated_content_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ModeratedContentDto _$ModeratedContentDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'type',
      'author',
      'preview',
      'thumbnailUrl',
      'status',
      'hiddenReason',
      'createdAt',
    ],
    disallowNullValues: const ['id', 'type', 'author', 'status', 'createdAt'],
  );
  return ModeratedContentDto(
    id: json['id'] as String,
    type: ModeratedContentDto._read_type(json['type']),
    author: MemberRef.fromJson(json['author'] as Map<String, dynamic>),
    preview: json['preview'] as String?,
    thumbnailUrl: json['thumbnailUrl'] as String?,
    status: ModeratedContentDto._read_status(json['status']),
    hiddenReason: json['hiddenReason'] as String?,
    createdAt: json['createdAt'] as String,
    additionalProperties:
        ModeratedContentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ModeratedContentDto._readExtras(
            ModeratedContentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ModeratedContentDtoToJson(
  ModeratedContentDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'type': ?ModeratedContentDto._write_type(instance.type),
  'author': instance.author.toJson(),
  'preview': instance.preview,
  'thumbnailUrl': instance.thumbnailUrl,
  'status': ?ModeratedContentDto._write_status(instance.status),
  'hiddenReason': instance.hiddenReason,
  'createdAt': instance.createdAt,
};
