// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'like_state_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

LikeStateDto _$LikeStateDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'liked', 'likeCount'],
    disallowNullValues: const ['id', 'liked', 'likeCount'],
  );
  return LikeStateDto(
    id: json['id'] as String,
    liked: json['liked'] as bool,
    likeCount: LikeStateDto._read_likeCount(json['likeCount']),
    additionalProperties:
        LikeStateDto._extras(json, 'additionalProperties') == null
        ? const {}
        : LikeStateDto._readExtras(
            LikeStateDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$LikeStateDtoToJson(LikeStateDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'liked': instance.liked,
      'likeCount': ?LikeStateDto._write_likeCount(instance.likeCount),
    };
