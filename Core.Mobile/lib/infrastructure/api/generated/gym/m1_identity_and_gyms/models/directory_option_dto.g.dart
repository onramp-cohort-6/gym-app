// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'directory_option_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

DirectoryOptionDto _$DirectoryOptionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['code', 'nameEn', 'nameAr'],
    disallowNullValues: const ['code', 'nameEn', 'nameAr'],
  );
  return DirectoryOptionDto(
    code: json['code'] as String,
    nameEn: json['nameEn'] as String,
    nameAr: json['nameAr'] as String,
    additionalProperties:
        DirectoryOptionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : DirectoryOptionDto._readExtras(
            DirectoryOptionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$DirectoryOptionDtoToJson(DirectoryOptionDto instance) =>
    <String, dynamic>{
      'code': instance.code,
      'nameEn': instance.nameEn,
      'nameAr': instance.nameAr,
    };
