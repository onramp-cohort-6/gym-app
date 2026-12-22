// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'partner_request_accepted_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PartnerRequestAcceptedDto _$PartnerRequestAcceptedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['partnershipId', 'conversationId'],
    disallowNullValues: const ['partnershipId', 'conversationId'],
  );
  return PartnerRequestAcceptedDto(
    partnershipId: json['partnershipId'] as String,
    conversationId: json['conversationId'] as String,
    additionalProperties:
        PartnerRequestAcceptedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PartnerRequestAcceptedDto._readExtras(
            PartnerRequestAcceptedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PartnerRequestAcceptedDtoToJson(
  PartnerRequestAcceptedDto instance,
) => <String, dynamic>{
  'partnershipId': instance.partnershipId,
  'conversationId': instance.conversationId,
};
