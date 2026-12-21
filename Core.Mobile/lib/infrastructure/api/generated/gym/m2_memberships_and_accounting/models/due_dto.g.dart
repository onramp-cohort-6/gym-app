// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'due_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

DueDto _$DueDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'member',
      'subscriptionId',
      'amount',
      'dueOn',
      'status',
      'paymentId',
      'waivedReason',
    ],
    disallowNullValues: const ['id', 'member', 'amount', 'dueOn', 'status'],
  );
  return DueDto(
    id: json['id'] as String,
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    subscriptionId: json['subscriptionId'] as String?,
    amount: json['amount'] as num,
    dueOn: json['dueOn'] as String,
    status: DueDto._read_status(json['status']),
    paymentId: json['paymentId'] as String?,
    waivedReason: json['waivedReason'] as String?,
    additionalProperties: DueDto._extras(json, 'additionalProperties') == null
        ? const {}
        : DueDto._readExtras(DueDto._extras(json, 'additionalProperties')),
  );
}

Map<String, dynamic> _$DueDtoToJson(DueDto instance) => <String, dynamic>{
  'id': instance.id,
  'member': instance.member.toJson(),
  'subscriptionId': instance.subscriptionId,
  'amount': instance.amount,
  'dueOn': instance.dueOn,
  'status': ?DueDto._write_status(instance.status),
  'paymentId': instance.paymentId,
  'waivedReason': instance.waivedReason,
};
