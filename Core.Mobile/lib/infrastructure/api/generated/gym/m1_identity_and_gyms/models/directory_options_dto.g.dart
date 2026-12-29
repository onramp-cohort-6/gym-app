// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'directory_options_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

DirectoryOptionsDto _$DirectoryOptionsDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['cities', 'amenities'],
    disallowNullValues: const ['cities', 'amenities'],
  );
  return DirectoryOptionsDto(
    cities: (json['cities'] as List<dynamic>)
        .map((e) => DirectoryOptionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    amenities: (json['amenities'] as List<dynamic>)
        .map((e) => DirectoryOptionDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    additionalProperties:
        DirectoryOptionsDto._extras(json, 'additionalProperties') == null
        ? const {}
        : DirectoryOptionsDto._readExtras(
            DirectoryOptionsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$DirectoryOptionsDtoToJson(
  DirectoryOptionsDto instance,
) => <String, dynamic>{
  'cities': instance.cities.map((e) => e.toJson()).toList(),
  'amenities': instance.amenities.map((e) => e.toJson()).toList(),
};
