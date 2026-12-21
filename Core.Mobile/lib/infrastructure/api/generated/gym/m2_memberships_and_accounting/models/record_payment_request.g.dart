// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'record_payment_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

RecordPaymentRequest _$RecordPaymentRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'userId',
      'amount',
      'method',
      'kind',
      'dueIds',
      'note',
    ],
    disallowNullValues: const ['userId', 'amount', 'method', 'kind', 'dueIds'],
  );
  return RecordPaymentRequest(
    userId: json['userId'] as String,
    amount: json['amount'] as num,
    method: RecordPaymentRequest._read_method(json['method']),
    kind: RecordPaymentRequest._read_kind(json['kind']),
    dueIds: (json['dueIds'] as List<dynamic>).map((e) => e as String).toList(),
    note: json['note'] as String?,
    additionalProperties:
        RecordPaymentRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : RecordPaymentRequest._readExtras(
            RecordPaymentRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$RecordPaymentRequestToJson(
  RecordPaymentRequest instance,
) => <String, dynamic>{
  'userId': instance.userId,
  'amount': instance.amount,
  'method': ?RecordPaymentRequest._write_method(instance.method),
  'kind': ?RecordPaymentRequest._write_kind(instance.kind),
  'dueIds': instance.dueIds,
  'note': instance.note,
};
