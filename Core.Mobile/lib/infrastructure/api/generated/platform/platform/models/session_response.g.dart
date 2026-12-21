// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'session_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SessionResponse _$SessionResponseFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'sessionId',
      'ipAddress',
      'userAgent',
      'createdAt',
      'expiresAt',
      'isCurrentSession',
      'isSuspicious',
      'anomalyReasons',
    ],
    disallowNullValues: const [
      'sessionId',
      'createdAt',
      'expiresAt',
      'isCurrentSession',
      'isSuspicious',
      'anomalyReasons',
    ],
  );
  return SessionResponse(
    sessionId: json['sessionId'] as String,
    ipAddress: json['ipAddress'] as String?,
    userAgent: json['userAgent'] as String?,
    createdAt: json['createdAt'] as String,
    expiresAt: json['expiresAt'] as String,
    isCurrentSession: json['isCurrentSession'] as bool,
    isSuspicious: json['isSuspicious'] as bool,
    anomalyReasons: (json['anomalyReasons'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    additionalProperties:
        SessionResponse._extras(json, 'additionalProperties') == null
        ? const {}
        : SessionResponse._readExtras(
            SessionResponse._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SessionResponseToJson(SessionResponse instance) =>
    <String, dynamic>{
      'sessionId': instance.sessionId,
      'ipAddress': instance.ipAddress,
      'userAgent': instance.userAgent,
      'createdAt': instance.createdAt,
      'expiresAt': instance.expiresAt,
      'isCurrentSession': instance.isCurrentSession,
      'isSuspicious': instance.isSuspicious,
      'anomalyReasons': instance.anomalyReasons,
    };
