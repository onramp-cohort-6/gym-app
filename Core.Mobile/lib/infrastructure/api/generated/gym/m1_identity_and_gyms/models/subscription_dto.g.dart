// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'subscription_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SubscriptionDto _$SubscriptionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'member',
      'planId',
      'planName',
      'startsOn',
      'expiresOn',
      'status',
      'priceAtPurchase',
      'discountAmount',
      'renewedFromId',
      'frozenDays',
    ],
    disallowNullValues: const [
      'id',
      'member',
      'planId',
      'planName',
      'startsOn',
      'expiresOn',
      'status',
      'priceAtPurchase',
      'discountAmount',
      'frozenDays',
    ],
  );
  return SubscriptionDto(
    id: json['id'] as String,
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    planId: json['planId'] as String,
    planName: json['planName'] as String,
    startsOn: json['startsOn'] as String,
    expiresOn: json['expiresOn'] as String,
    status: SubscriptionDto._read_status(json['status']),
    priceAtPurchase: json['priceAtPurchase'] as num,
    discountAmount: json['discountAmount'] as num,
    renewedFromId: json['renewedFromId'] as String?,
    frozenDays: SubscriptionDto._read_frozenDays(json['frozenDays']),
    additionalProperties:
        SubscriptionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : SubscriptionDto._readExtras(
            SubscriptionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SubscriptionDtoToJson(SubscriptionDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'member': instance.member.toJson(),
      'planId': instance.planId,
      'planName': instance.planName,
      'startsOn': instance.startsOn,
      'expiresOn': instance.expiresOn,
      'status': ?SubscriptionDto._write_status(instance.status),
      'priceAtPurchase': instance.priceAtPurchase,
      'discountAmount': instance.discountAmount,
      'renewedFromId': instance.renewedFromId,
      'frozenDays': ?SubscriptionDto._write_frozenDays(instance.frozenDays),
    };
