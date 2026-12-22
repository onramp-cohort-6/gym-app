// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'partnership_ended_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PartnershipEndedDto _$PartnershipEndedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'endedAt'],
    disallowNullValues: const ['id', 'status', 'endedAt'],
  );
  return PartnershipEndedDto(
    id: json['id'] as String,
    status: PartnershipEndedDto._read_status(json['status']),
    endedAt: json['endedAt'] as String,
    additionalProperties:
        PartnershipEndedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PartnershipEndedDto._readExtras(
            PartnershipEndedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PartnershipEndedDtoToJson(
  PartnershipEndedDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?PartnershipEndedDto._write_status(instance.status),
  'endedAt': instance.endedAt,
};
