// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'chat_message_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ChatMessageDto _$ChatMessageDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'senderUserId',
      'senderName',
      'senderAvatarUrl',
      'body',
      'status',
      'sentAt',
      'replyToStory',
    ],
    disallowNullValues: const [
      'id',
      'senderUserId',
      'senderName',
      'body',
      'status',
      'sentAt',
    ],
  );
  return ChatMessageDto(
    id: json['id'] as String,
    senderUserId: json['senderUserId'] as String,
    senderName: json['senderName'] as String,
    senderAvatarUrl: json['senderAvatarUrl'] as String?,
    body: json['body'] as String,
    status: ChatMessageDto._read_status(json['status']),
    sentAt: json['sentAt'] as String,
    replyToStory: json['replyToStory'] == null
        ? null
        : ReplyToStoryDto.fromJson(
            json['replyToStory'] as Map<String, dynamic>,
          ),
    additionalProperties:
        ChatMessageDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ChatMessageDto._readExtras(
            ChatMessageDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ChatMessageDtoToJson(ChatMessageDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'senderUserId': instance.senderUserId,
      'senderName': instance.senderName,
      'senderAvatarUrl': instance.senderAvatarUrl,
      'body': instance.body,
      'status': ?ChatMessageDto._write_status(instance.status),
      'sentAt': instance.sentAt,
      'replyToStory': instance.replyToStory?.toJson(),
    };
