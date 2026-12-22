// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'content_hidden_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ContentHiddenDto _$ContentHiddenDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['userId', 'contentHidden'],
    disallowNullValues: const ['userId', 'contentHidden'],
  );
  return ContentHiddenDto(
    userId: json['userId'] as String,
    contentHidden: json['contentHidden'] as bool,
    additionalProperties:
        ContentHiddenDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ContentHiddenDto._readExtras(
            ContentHiddenDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ContentHiddenDtoToJson(ContentHiddenDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'contentHidden': instance.contentHidden,
    };
