// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'partnership_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PartnershipDto _$PartnershipDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'partner',
      'status',
      'startedAt',
      'endedAt',
      'conversationId',
    ],
    disallowNullValues: const [
      'id',
      'partner',
      'status',
      'startedAt',
      'conversationId',
    ],
  );
  return PartnershipDto(
    id: json['id'] as String,
    partner: MemberRef.fromJson(json['partner'] as Map<String, dynamic>),
    status: PartnershipDto._read_status(json['status']),
    startedAt: json['startedAt'] as String,
    endedAt: json['endedAt'] as String?,
    conversationId: json['conversationId'] as String,
    additionalProperties:
        PartnershipDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PartnershipDto._readExtras(
            PartnershipDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PartnershipDtoToJson(PartnershipDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'partner': instance.partner.toJson(),
      'status': ?PartnershipDto._write_status(instance.status),
      'startedAt': instance.startedAt,
      'endedAt': instance.endedAt,
      'conversationId': instance.conversationId,
    };
