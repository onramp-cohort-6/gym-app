// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'partner_request_state_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PartnerRequestStateDto _$PartnerRequestStateDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'status'],
    disallowNullValues: const ['id', 'status'],
  );
  return PartnerRequestStateDto(
    id: json['id'] as String,
    status: PartnerRequestStateDto._read_status(json['status']),
    additionalProperties:
        PartnerRequestStateDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PartnerRequestStateDto._readExtras(
            PartnerRequestStateDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PartnerRequestStateDtoToJson(
  PartnerRequestStateDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'status': ?PartnerRequestStateDto._write_status(instance.status),
};
