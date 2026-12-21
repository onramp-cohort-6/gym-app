// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_subscription_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateSubscriptionRequest _$CreateSubscriptionRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['userId', 'planId', 'startsOn', 'discountAmount'],
    disallowNullValues: const ['userId', 'planId', 'startsOn'],
  );
  return CreateSubscriptionRequest(
    userId: json['userId'] as String,
    planId: json['planId'] as String,
    startsOn: json['startsOn'] as String,
    discountAmount: json['discountAmount'] as num?,
    additionalProperties:
        CreateSubscriptionRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CreateSubscriptionRequest._readExtras(
            CreateSubscriptionRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CreateSubscriptionRequestToJson(
  CreateSubscriptionRequest instance,
) => <String, dynamic>{
  'userId': instance.userId,
  'planId': instance.planId,
  'startsOn': instance.startsOn,
  'discountAmount': instance.discountAmount,
};
