// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'conversation_list_item_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ConversationListItemDto _$ConversationListItemDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'type',
      'name',
      'partner',
      'lastMessage',
      'unreadCount',
      'isMuted',
      'isReadOnly',
      'lastActivityAt',
    ],
    disallowNullValues: const [
      'id',
      'type',
      'unreadCount',
      'isMuted',
      'isReadOnly',
      'lastActivityAt',
    ],
  );
  return ConversationListItemDto(
    id: json['id'] as String,
    type: ConversationListItemDto._read_type(json['type']),
    name: json['name'] as String?,
    partner: json['partner'] == null
        ? null
        : MemberRef.fromJson(json['partner'] as Map<String, dynamic>),
    lastMessage: json['lastMessage'] == null
        ? null
        : LastMessageDto.fromJson(json['lastMessage'] as Map<String, dynamic>),
    unreadCount: ConversationListItemDto._read_unreadCount(json['unreadCount']),
    isMuted: json['isMuted'] as bool,
    isReadOnly: json['isReadOnly'] as bool,
    lastActivityAt: json['lastActivityAt'] as String,
    additionalProperties:
        ConversationListItemDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ConversationListItemDto._readExtras(
            ConversationListItemDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ConversationListItemDtoToJson(
  ConversationListItemDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'type': ?ConversationListItemDto._write_type(instance.type),
  'name': instance.name,
  'partner': instance.partner?.toJson(),
  'lastMessage': instance.lastMessage?.toJson(),
  'unreadCount': ?ConversationListItemDto._write_unreadCount(
    instance.unreadCount,
  ),
  'isMuted': instance.isMuted,
  'isReadOnly': instance.isReadOnly,
  'lastActivityAt': instance.lastActivityAt,
};
