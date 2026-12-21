// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'series_cancelled_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SeriesCancelledDto _$SeriesCancelledDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['seriesId', 'sessionsCancelled'],
    disallowNullValues: const ['seriesId', 'sessionsCancelled'],
  );
  return SeriesCancelledDto(
    seriesId: json['seriesId'] as String,
    sessionsCancelled: SeriesCancelledDto._read_sessionsCancelled(
      json['sessionsCancelled'],
    ),
    additionalProperties:
        SeriesCancelledDto._extras(json, 'additionalProperties') == null
        ? const {}
        : SeriesCancelledDto._readExtras(
            SeriesCancelledDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SeriesCancelledDtoToJson(SeriesCancelledDto instance) =>
    <String, dynamic>{
      'seriesId': instance.seriesId,
      'sessionsCancelled': ?SeriesCancelledDto._write_sessionsCancelled(
        instance.sessionsCancelled,
      ),
    };
