// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'conversation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ConversationDto _$ConversationDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'type',
      'name',
      'partner',
      'isReadOnly',
      'isMuted',
      'partnerLastReadAt',
    ],
    disallowNullValues: const ['id', 'type', 'isReadOnly', 'isMuted'],
  );
  return ConversationDto(
    id: json['id'] as String,
    type: ConversationDto._read_type(json['type']),
    name: json['name'] as String?,
    partner: json['partner'] == null
        ? null
        : MemberRef.fromJson(json['partner'] as Map<String, dynamic>),
    isReadOnly: json['isReadOnly'] as bool,
    isMuted: json['isMuted'] as bool,
    partnerLastReadAt: json['partnerLastReadAt'] as String?,
    additionalProperties:
        ConversationDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ConversationDto._readExtras(
            ConversationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ConversationDtoToJson(ConversationDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'type': ?ConversationDto._write_type(instance.type),
      'name': instance.name,
      'partner': instance.partner?.toJson(),
      'isReadOnly': instance.isReadOnly,
      'isMuted': instance.isMuted,
      'partnerLastReadAt': instance.partnerLastReadAt,
    };
