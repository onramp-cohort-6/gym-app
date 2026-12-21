// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'check_in_correction_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CheckInCorrectionRequest _$CheckInCorrectionRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['userId', 'localDate', 'reason'],
    disallowNullValues: const ['userId', 'localDate', 'reason'],
  );
  return CheckInCorrectionRequest(
    userId: json['userId'] as String,
    localDate: json['localDate'] as String,
    reason: json['reason'] as String,
    additionalProperties:
        CheckInCorrectionRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : CheckInCorrectionRequest._readExtras(
            CheckInCorrectionRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$CheckInCorrectionRequestToJson(
  CheckInCorrectionRequest instance,
) => <String, dynamic>{
  'userId': instance.userId,
  'localDate': instance.localDate,
  'reason': instance.reason,
};
