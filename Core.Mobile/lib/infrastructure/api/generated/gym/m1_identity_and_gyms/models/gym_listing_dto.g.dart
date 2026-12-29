// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'gym_listing_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

GymListingDto _$GymListingDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'isListed',
      'name',
      'logoUrl',
      'description',
      'city',
      'area',
      'address',
      'latitude',
      'longitude',
      'phone',
      'showPhone',
      'openingHours',
      'amenities',
    ],
    disallowNullValues: const [
      'isListed',
      'name',
      'showPhone',
      'openingHours',
      'amenities',
    ],
  );
  return GymListingDto(
    isListed: json['isListed'] as bool,
    name: json['name'] as String,
    logoUrl: json['logoUrl'] as String?,
    description: json['description'] as String?,
    city: json['city'] as String?,
    area: json['area'] as String?,
    address: json['address'] as String?,
    latitude: json['latitude'] as num?,
    longitude: json['longitude'] as num?,
    phone: json['phone'] as String?,
    showPhone: json['showPhone'] as bool,
    openingHours: (json['openingHours'] as List<dynamic>)
        .map((e) => GymOpeningHoursDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    amenities: (json['amenities'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    additionalProperties:
        GymListingDto._extras(json, 'additionalProperties') == null
        ? const {}
        : GymListingDto._readExtras(
            GymListingDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$GymListingDtoToJson(GymListingDto instance) =>
    <String, dynamic>{
      'isListed': instance.isListed,
      'name': instance.name,
      'logoUrl': instance.logoUrl,
      'description': instance.description,
      'city': instance.city,
      'area': instance.area,
      'address': instance.address,
      'latitude': instance.latitude,
      'longitude': instance.longitude,
      'phone': instance.phone,
      'showPhone': instance.showPhone,
      'openingHours': instance.openingHours.map((e) => e.toJson()).toList(),
      'amenities': instance.amenities,
    };
