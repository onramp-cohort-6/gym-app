// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'directory_gym_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

DirectoryGymDto _$DirectoryGymDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'gymId',
      'name',
      'logoUrl',
      'description',
      'city',
      'area',
      'address',
      'latitude',
      'longitude',
      'openingHours',
      'amenities',
      'phone',
    ],
    disallowNullValues: const [
      'gymId',
      'name',
      'city',
      'address',
      'latitude',
      'longitude',
      'openingHours',
      'amenities',
    ],
  );
  return DirectoryGymDto(
    gymId: json['gymId'] as String,
    name: json['name'] as String,
    logoUrl: json['logoUrl'] as String?,
    description: json['description'] as String?,
    city: json['city'] as String,
    area: json['area'] as String?,
    address: json['address'] as String,
    latitude: json['latitude'] as num,
    longitude: json['longitude'] as num,
    openingHours: (json['openingHours'] as List<dynamic>)
        .map((e) => GymOpeningHoursDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    amenities: (json['amenities'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    phone: json['phone'] as String?,
    additionalProperties:
        DirectoryGymDto._extras(json, 'additionalProperties') == null
        ? const {}
        : DirectoryGymDto._readExtras(
            DirectoryGymDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$DirectoryGymDtoToJson(DirectoryGymDto instance) =>
    <String, dynamic>{
      'gymId': instance.gymId,
      'name': instance.name,
      'logoUrl': instance.logoUrl,
      'description': instance.description,
      'city': instance.city,
      'area': instance.area,
      'address': instance.address,
      'latitude': instance.latitude,
      'longitude': instance.longitude,
      'openingHours': instance.openingHours.map((e) => e.toJson()).toList(),
      'amenities': instance.amenities,
      'phone': instance.phone,
    };
