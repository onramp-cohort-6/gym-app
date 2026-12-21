// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'escalation_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

EscalationRowDto _$EscalationRowDtoFromJson(Map<String, dynamic> json) {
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
    ],
    disallowNullValues: const [
      'id',
      'status',
      'reason',
      'member',
      'question',
      'createdAt',
    ],
  );
  return EscalationRowDto(
    id: json['id'] as String,
    status: EscalationRowDto._read_status(json['status']),
    reason: EscalationRowDto._read_reason(json['reason']),
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    question: json['question'] as String,
    createdAt: json['createdAt'] as String,
    assignedToName: json['assignedToName'] as String?,
    answeredAt: json['answeredAt'] as String?,
    additionalProperties:
        EscalationRowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : EscalationRowDto._readExtras(
            EscalationRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$EscalationRowDtoToJson(EscalationRowDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'status': ?EscalationRowDto._write_status(instance.status),
      'reason': ?EscalationRowDto._write_reason(instance.reason),
      'member': instance.member.toJson(),
      'question': instance.question,
      'createdAt': instance.createdAt,
      'assignedToName': instance.assignedToName,
      'answeredAt': instance.answeredAt,
    };
