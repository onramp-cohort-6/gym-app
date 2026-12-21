// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'subscription_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SubscriptionCreatedDto _$SubscriptionCreatedDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['subscription', 'due'],
    disallowNullValues: const ['subscription', 'due'],
  );
  return SubscriptionCreatedDto(
    subscription: SubscriptionDto.fromJson(
      json['subscription'] as Map<String, dynamic>,
    ),
    due: DueDto.fromJson(json['due'] as Map<String, dynamic>),
    additionalProperties:
        SubscriptionCreatedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : SubscriptionCreatedDto._readExtras(
            SubscriptionCreatedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SubscriptionCreatedDtoToJson(
  SubscriptionCreatedDto instance,
) => <String, dynamic>{
  'subscription': instance.subscription.toJson(),
  'due': instance.due.toJson(),
};
