// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'last_message_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

LastMessageDto _$LastMessageDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['senderName', 'bodyPreview', 'sentAt', 'status'],
    disallowNullValues: const ['senderName', 'bodyPreview', 'sentAt', 'status'],
  );
  return LastMessageDto(
    senderName: json['senderName'] as String,
    bodyPreview: json['bodyPreview'] as String,
    sentAt: json['sentAt'] as String,
    status: LastMessageDto._read_status(json['status']),
    additionalProperties:
        LastMessageDto._extras(json, 'additionalProperties') == null
        ? const {}
        : LastMessageDto._readExtras(
            LastMessageDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$LastMessageDtoToJson(LastMessageDto instance) =>
    <String, dynamic>{
      'senderName': instance.senderName,
      'bodyPreview': instance.bodyPreview,
      'sentAt': instance.sentAt,
      'status': ?LastMessageDto._write_status(instance.status),
    };
