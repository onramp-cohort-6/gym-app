// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'escalation_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

EscalationDto _$EscalationDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'status',
      'reason',
      'member',
      'question',
      'createdAt',
      'assignedToName',
      'answeredAt',
      'draftReply',
      'recentMessages',
    ],
    disallowNullValues: const [
      'id',
      'status',
      'reason',
      'member',
      'question',
      'createdAt',
      'recentMessages',
    ],
  );
  return EscalationDto(
    id: json['id'] as String,
    status: EscalationDto._read_status(json['status']),
    reason: EscalationDto._read_reason(json['reason']),
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    question: json['question'] as String,
    createdAt: json['createdAt'] as String,
    assignedToName: json['assignedToName'] as String?,
    answeredAt: json['answeredAt'] as String?,
    draftReply: json['draftReply'] as String?,
    recentMessages: (json['recentMessages'] as List<dynamic>)
        .map((e) => AssistantMessageDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        EscalationDto._extras(json, 'additionalProperties') == null
        ? const {}
        : EscalationDto._readExtras(
            EscalationDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$EscalationDtoToJson(EscalationDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?EscalationDto._write_status(instance.status),
      'reason': ?EscalationDto._write_reason(instance.reason),
      'member': instance.member.toJson(),
      'question': instance.question,
      'createdAt': instance.createdAt,
      'assignedToName': instance.assignedToName,
      'answeredAt': instance.answeredAt,
      'draftReply': instance.draftReply,
      'recentMessages': instance.recentMessages.map((e) => e.toJson()).toList(),
    };
