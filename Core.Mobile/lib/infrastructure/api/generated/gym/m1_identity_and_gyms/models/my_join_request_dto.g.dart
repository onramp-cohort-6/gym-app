// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'my_join_request_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MyJoinRequestDto _$MyJoinRequestDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'gymId',
      'gymName',
      'logoUrl',
      'source',
      'requestedAt',
    ],
    disallowNullValues: const [
      'id',
      'gymId',
      'gymName',
      'source',
      'requestedAt',
    ],
  );
  return MyJoinRequestDto(
    id: json['id'] as String,
    gymId: json['gymId'] as String,
    gymName: json['gymName'] as String,
    logoUrl: json['logoUrl'] as String?,
    source: MyJoinRequestDto._read_source(json['source']),
    requestedAt: json['requestedAt'] as String,
    additionalProperties:
        MyJoinRequestDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MyJoinRequestDto._readExtras(
            MyJoinRequestDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MyJoinRequestDtoToJson(MyJoinRequestDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'gymId': instance.gymId,
      'gymName': instance.gymName,
      'logoUrl': instance.logoUrl,
      'source': ?MyJoinRequestDto._write_source(instance.source),
      'requestedAt': instance.requestedAt,
    };
