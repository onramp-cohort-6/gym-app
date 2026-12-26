// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'check_in_qr_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CheckInQrDto _$CheckInQrDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['qrToken', 'gymName'],
    disallowNullValues: const ['qrToken', 'gymName'],
  );
  return CheckInQrDto(
    qrToken: json['qrToken'] as String,
    gymName: json['gymName'] as String,
    additionalProperties:
        CheckInQrDto._extras(json, 'additionalProperties') == null
        ? const {}
        : CheckInQrDto._readExtras(
            CheckInQrDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CheckInQrDtoToJson(CheckInQrDto instance) =>
    <String, dynamic>{'qrToken': instance.qrToken, 'gymName': instance.gymName};
