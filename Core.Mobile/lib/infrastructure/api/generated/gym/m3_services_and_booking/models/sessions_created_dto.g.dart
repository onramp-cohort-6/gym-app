// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'sessions_created_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SessionsCreatedDto _$SessionsCreatedDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['sessionId', 'seriesId', 'sessions'],
    disallowNullValues: const ['sessions'],
  );
  return SessionsCreatedDto(
    sessionId: json['sessionId'] as String?,
    seriesId: json['seriesId'] as String?,
    sessions: (json['sessions'] as List<dynamic>)
        .map((e) => StaffSessionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        SessionsCreatedDto._extras(json, 'additionalProperties') == null
        ? const {}
        : SessionsCreatedDto._readExtras(
            SessionsCreatedDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SessionsCreatedDtoToJson(SessionsCreatedDto instance) =>
    <String, dynamic>{
      'sessionId': instance.sessionId,
      'seriesId': instance.seriesId,
      'sessions': instance.sessions.map((e) => e.toJson()).toList(),
    };
