// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'my_check_in_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MyCheckInDto _$MyCheckInDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['id', 'checkedInAt', 'pointsEarned'],
    disallowNullValues: const ['id', 'checkedInAt', 'pointsEarned'],
  );
  return MyCheckInDto(
    id: json['id'] as String,
    checkedInAt: json['checkedInAt'] as String,
    pointsEarned: MyCheckInDto._read_pointsEarned(json['pointsEarned']),
    additionalProperties:
        MyCheckInDto._extras(json, 'additionalProperties') == null
        ? const {}
        : MyCheckInDto._readExtras(
            MyCheckInDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MyCheckInDtoToJson(MyCheckInDto instance) =>
    <String, dynamic>{
      'id': instance.id,
      'checkedInAt': instance.checkedInAt,
      'pointsEarned': ?MyCheckInDto._write_pointsEarned(instance.pointsEarned),
    };
