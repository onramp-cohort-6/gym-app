// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_partner_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreatePartnerRequest _$CreatePartnerRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['targetUserId', 'suggestedTime', 'message'],
    disallowNullValues: const ['targetUserId'],
  );
  return CreatePartnerRequest(
    targetUserId: json['targetUserId'] as String,
    suggestedTime: json['suggestedTime'] as String?,
    message: json['message'] as String?,
    additionalProperties:
        CreatePartnerRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreatePartnerRequest._readExtras(
            CreatePartnerRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreatePartnerRequestToJson(
  CreatePartnerRequest instance,
) => <String, dynamic>{
  'targetUserId': instance.targetUserId,
  'suggestedTime': instance.suggestedTime,
  'message': instance.message,
};
