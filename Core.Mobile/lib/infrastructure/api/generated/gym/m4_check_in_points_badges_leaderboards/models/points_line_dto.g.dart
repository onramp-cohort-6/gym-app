// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'points_line_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PointsLineDto _$PointsLineDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['label', 'points'],
    disallowNullValues: const ['label', 'points'],
  );
  return PointsLineDto(
    label: json['label'] as String,
    points: PointsLineDto._read_points(json['points']),
    additionalProperties:
        PointsLineDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PointsLineDto._readExtras(
            PointsLineDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PointsLineDtoToJson(PointsLineDto instance) =>
    <String, dynamic>{
      'label': instance.label,
      'points': ?PointsLineDto._write_points(instance.points),
    };
