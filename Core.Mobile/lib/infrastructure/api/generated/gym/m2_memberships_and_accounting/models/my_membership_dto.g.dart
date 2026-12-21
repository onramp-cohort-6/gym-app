// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'my_membership_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MyMembershipDto _$MyMembershipDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['currentSubscription', 'openDues', 'recentReceipts'],
    disallowNullValues: const ['openDues', 'recentReceipts'],
  );
  return MyMembershipDto(
    currentSubscription: json['currentSubscription'] == null
        ? null
        : SubscriptionDto.fromJson(
            json['currentSubscription'] as Map<String, dynamic>,
          ),
    openDues: (json['openDues'] as List<dynamic>)
        .map((e) => DueDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    recentReceipts: (json['recentReceipts'] as List<dynamic>)
        .map((e) => ReceiptSummaryDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        MyMembershipDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MyMembershipDto._readExtras(
            MyMembershipDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MyMembershipDtoToJson(MyMembershipDto instance) =>
    <String, dynamic>{
      'currentSubscription': instance.currentSubscription?.toJson(),
      'openDues': instance.openDues.map((e) => e.toJson()).toList(),
      'recentReceipts': instance.recentReceipts.map((e) => e.toJson()).toList(),
    };
