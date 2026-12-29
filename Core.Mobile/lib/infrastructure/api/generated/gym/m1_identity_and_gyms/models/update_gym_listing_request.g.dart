// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_gym_listing_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdateGymListingRequest _$UpdateGymListingRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'isListed',
      'description',
      'city',
      'area',
      'address',
      'latitude',
      'longitude',
      'showPhone',
      'openingHours',
      'amenities',
    ],
  );
  return UpdateGymListingRequest(
    isListed: json['isListed'] as bool?,
    description: json['description'] as String?,
    city: json['city'] as String?,
    area: json['area'] as String?,
    address: json['address'] as String?,
    latitude: json['latitude'] as num?,
    longitude: json['longitude'] as num?,
    showPhone: json['showPhone'] as bool?,
    openingHours: (json['openingHours'] as List<dynamic>?)
        ?.map((e) => GymOpeningHoursDto.fromJson(e as Map<String, dynamic>))
        .toList(),
    amenities: (json['amenities'] as List<dynamic>?)
        ?.map((e) => e as String)
        .toList(),
    additionalProperties:
        UpdateGymListingRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : UpdateGymListingRequest._readExtras(
            UpdateGymListingRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdateGymListingRequestToJson(
  UpdateGymListingRequest instance,
) => <String, dynamic>{
  'isListed': instance.isListed,
  'description': instance.description,
  'city': instance.city,
  'area': instance.area,
  'address': instance.address,
  'latitude': instance.latitude,
  'longitude': instance.longitude,
  'showPhone': instance.showPhone,
  'openingHours': instance.openingHours?.map((e) => e.toJson()).toList(),
  'amenities': instance.amenities,
};
