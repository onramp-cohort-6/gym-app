// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'mfa_channel_retiring_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MfaChannelRetiringDto _$MfaChannelRetiringDtoFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['channel', 'deadline'],
    disallowNullValues: const ['channel', 'deadline'],
  );
  return MfaChannelRetiringDto(
    channel: json['channel'] as String,
    deadline: json['deadline'] as String,
    additionalProperties:
        MfaChannelRetiringDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MfaChannelRetiringDto._readExtras(
            MfaChannelRetiringDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MfaChannelRetiringDtoToJson(
  MfaChannelRetiringDto instance,
) => <String, dynamic>{
  'channel': instance.channel,
  'deadline': instance.deadline,
};
