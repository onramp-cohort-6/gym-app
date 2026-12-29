// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'directory_gym_row_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

DirectoryGymRowDto _$DirectoryGymRowDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['gymId', 'name', 'logoUrl', 'city', 'area'],
    disallowNullValues: const ['gymId', 'name', 'city'],
  );
  return DirectoryGymRowDto(
    gymId: json['gymId'] as String,
    name: json['name'] as String,
    logoUrl: json['logoUrl'] as String?,
    city: json['city'] as String,
    area: json['area'] as String?,
    additionalProperties:
        DirectoryGymRowDto._extras(json, 'additionalProperties') == null
        ? const {}
        : DirectoryGymRowDto._readExtras(
            DirectoryGymRowDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$DirectoryGymRowDtoToJson(DirectoryGymRowDto instance) =>
    <String, dynamic>{
      'gymId': instance.gymId,
      'name': instance.name,
      'logoUrl': instance.logoUrl,
      'city': instance.city,
      'area': instance.area,
    };
