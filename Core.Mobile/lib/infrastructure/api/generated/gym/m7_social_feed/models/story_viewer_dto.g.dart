// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'story_viewer_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

StoryViewerDto _$StoryViewerDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['member', 'viewedAt'],
    disallowNullValues: const ['member', 'viewedAt'],
  );
  return StoryViewerDto(
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    viewedAt: json['viewedAt'] as String,
    additionalProperties:
        StoryViewerDto._extras(json, 'additionalProperties') == null
        ? const {}
        : StoryViewerDto._readExtras(
            StoryViewerDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$StoryViewerDtoToJson(StoryViewerDto instance) =>
    <String, dynamic>{
      'member': instance.member.toJson(),
      'viewedAt': instance.viewedAt,
    };
