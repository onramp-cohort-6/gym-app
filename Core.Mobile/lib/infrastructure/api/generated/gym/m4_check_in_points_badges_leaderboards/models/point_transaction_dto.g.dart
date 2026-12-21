// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'point_transaction_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PointTransactionDto _$PointTransactionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'occurredAt',
      'points',
      'reason',
      'title',
      'detail',
      'originalPoints',
      'multiplier',
    ],
    disallowNullValues: const ['id', 'occurredAt', 'points', 'reason', 'title'],
  );
  return PointTransactionDto(
    id: json['id'] as String,
    occurredAt: json['occurredAt'] as String,
    points: PointTransactionDto._read_points(json['points']),
    reason: PointTransactionDto._read_reason(json['reason']),
    title: json['title'] as String,
    detail: json['detail'] as String?,
    originalPoints: PointTransactionDto._read_originalPoints(
      json['originalPoints'],
    ),
    multiplier: json['multiplier'] as num?,
    additionalProperties:
        PointTransactionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PointTransactionDto._readExtras(
            PointTransactionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PointTransactionDtoToJson(
  PointTransactionDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'occurredAt': instance.occurredAt,
  'points': ?PointTransactionDto._write_points(instance.points),
  'reason': ?PointTransactionDto._write_reason(instance.reason),
  'title': instance.title,
  'detail': instance.detail,
  'originalPoints': PointTransactionDto._write_originalPoints(
    instance.originalPoints,
  ),
  'multiplier': instance.multiplier,
};
