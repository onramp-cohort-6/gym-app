// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'invite_code_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

InviteCodeDto _$InviteCodeDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['inviteCode'],
    disallowNullValues: const ['inviteCode'],
  );
  return InviteCodeDto(
    inviteCode: json['inviteCode'] as String,
    additionalProperties:
        InviteCodeDto._extras(json, 'additionalProperties') == null
        ? const {}
        : InviteCodeDto._readExtras(
            InviteCodeDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$InviteCodeDtoToJson(InviteCodeDto instance) =>
    <String, dynamic>{'inviteCode': instance.inviteCode};
