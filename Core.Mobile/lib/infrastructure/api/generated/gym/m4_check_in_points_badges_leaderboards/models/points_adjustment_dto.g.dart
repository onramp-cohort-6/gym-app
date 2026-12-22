// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'points_adjustment_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PointsAdjustmentDto _$PointsAdjustmentDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['transactionId', 'balance'],
    disallowNullValues: const ['transactionId', 'balance'],
  );
  return PointsAdjustmentDto(
    transactionId: json['transactionId'] as String,
    balance: PointsAdjustmentDto._read_balance(json['balance']),
    additionalProperties:
        PointsAdjustmentDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PointsAdjustmentDto._readExtras(
            PointsAdjustmentDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PointsAdjustmentDtoToJson(
  PointsAdjustmentDto instance,
) => <String, dynamic>{
  'transactionId': instance.transactionId,
  'balance': ?PointsAdjustmentDto._write_balance(instance.balance),
};
