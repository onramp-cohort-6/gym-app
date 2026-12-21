// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'partner_request_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PartnerRequestCreatedDto _$PartnerRequestCreatedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status', 'expiresAt'],
    disallowNullValues: const ['id', 'status', 'expiresAt'],
  );
  return PartnerRequestCreatedDto(
    id: json['id'] as String,
    status: PartnerRequestCreatedDto._read_status(json['status']),
    expiresAt: json['expiresAt'] as String,
    additionalProperties:
        PartnerRequestCreatedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PartnerRequestCreatedDto._readExtras(
            PartnerRequestCreatedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PartnerRequestCreatedDtoToJson(
  PartnerRequestCreatedDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?PartnerRequestCreatedDto._write_status(instance.status),
  'expiresAt': instance.expiresAt,
};
