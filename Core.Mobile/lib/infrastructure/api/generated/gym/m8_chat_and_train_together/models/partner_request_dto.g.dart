// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'partner_request_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PartnerRequestDto _$PartnerRequestDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'userId',
      'displayName',
      'avatarUrl',
      'message',
      'suggestedTime',
      'status',
      'createdAt',
      'expiresAt',
      'canRequestFrom',
    ],
    disallowNullValues: const [
      'id',
      'userId',
      'displayName',
      'status',
      'createdAt',
      'expiresAt',
    ],
  );
  return PartnerRequestDto(
    id: json['id'] as String,
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    message: json['message'] as String?,
    suggestedTime: json['suggestedTime'] as String?,
    status: PartnerRequestDto._read_status(json['status']),
    createdAt: json['createdAt'] as String,
    expiresAt: json['expiresAt'] as String,
    canRequestFrom: json['canRequestFrom'] as String?,
    additionalProperties:
        PartnerRequestDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PartnerRequestDto._readExtras(
            PartnerRequestDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PartnerRequestDtoToJson(PartnerRequestDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'userId': instance.userId,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'message': instance.message,
      'suggestedTime': instance.suggestedTime,
      'status': ?PartnerRequestDto._write_status(instance.status),
      'createdAt': instance.createdAt,
      'expiresAt': instance.expiresAt,
      'canRequestFrom': instance.canRequestFrom,
    };
