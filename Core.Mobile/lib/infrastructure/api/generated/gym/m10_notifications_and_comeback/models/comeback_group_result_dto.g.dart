// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'comeback_group_result_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ComebackGroupResultDto _$ComebackGroupResultDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['total', 'returned', 'stillTracking', 'returnRate'],
    disallowNullValues: const [
      'total',
      'returned',
      'stillTracking',
      'returnRate',
    ],
  );
  return ComebackGroupResultDto(
    total: ComebackGroupResultDto._read_total(json['total']),
    returned: ComebackGroupResultDto._read_returned(json['returned']),
    stillTracking: ComebackGroupResultDto._read_stillTracking(
      json['stillTracking'],
    ),
    returnRate: json['returnRate'] as num,
    additionalProperties:
        ComebackGroupResultDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ComebackGroupResultDto._readExtras(
            ComebackGroupResultDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ComebackGroupResultDtoToJson(
  ComebackGroupResultDto instance,
) => <String, dynamic>{
  'total': ?ComebackGroupResultDto._write_total(instance.total),
  'returned': ?ComebackGroupResultDto._write_returned(instance.returned),
  'stillTracking': ?ComebackGroupResultDto._write_stillTracking(
    instance.stillTracking,
  ),
  'returnRate': instance.returnRate,
};
