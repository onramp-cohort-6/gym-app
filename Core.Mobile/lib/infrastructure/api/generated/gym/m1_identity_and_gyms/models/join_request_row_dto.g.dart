// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'join_request_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

JoinRequestRowDto _$JoinRequestRowDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'userId',
      'displayName',
      'avatarUrl',
      'requestedAt',
      'status',
      'referredByName',
      'decidedAt',
      'decidedByName',
      'isBlocked',
    ],
    disallowNullValues: const [
      'userId',
      'displayName',
      'requestedAt',
      'status',
      'isBlocked',
    ],
  );
  return JoinRequestRowDto(
    userId: json['userId'] as String,
    displayName: json['displayName'] as String,
    avatarUrl: json['avatarUrl'] as String?,
    requestedAt: json['requestedAt'] as String,
    status: JoinRequestRowDto._read_status(json['status']),
    referredByName: json['referredByName'] as String?,
    decidedAt: json['decidedAt'] as String?,
    decidedByName: json['decidedByName'] as String?,
    isBlocked: json['isBlocked'] as bool,
    additionalProperties:
        JoinRequestRowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : JoinRequestRowDto._readExtras(
            JoinRequestRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$JoinRequestRowDtoToJson(JoinRequestRowDto instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'displayName': instance.displayName,
      'avatarUrl': instance.avatarUrl,
      'requestedAt': instance.requestedAt,
      'status': ?JoinRequestRowDto._write_status(instance.status),
      'referredByName': instance.referredByName,
      'decidedAt': instance.decidedAt,
      'decidedByName': instance.decidedByName,
      'isBlocked': instance.isBlocked,
    };
