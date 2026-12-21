// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'points_adjustment_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PointsAdjustmentRequest _$PointsAdjustmentRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['points', 'reason'],
    disallowNullValues: const ['points', 'reason'],
  );
  return PointsAdjustmentRequest(
    points: PointsAdjustmentRequest._read_points(json['points']),
    reason: json['reason'] as String,
    additionalProperties:
        PointsAdjustmentRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : PointsAdjustmentRequest._readExtras(
            PointsAdjustmentRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PointsAdjustmentRequestToJson(
  PointsAdjustmentRequest instance,
) => <String, dynamic>{
  'points': ?PointsAdjustmentRequest._write_points(instance.points),
  'reason': instance.reason,
};
