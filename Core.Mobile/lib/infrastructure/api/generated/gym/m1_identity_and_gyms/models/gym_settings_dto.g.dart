// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'gym_settings_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

GymSettingsDto _$GymSettingsDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'address',
      'phone',
      'description',
      'latitude',
      'longitude',
      'checkInRadiusMeters',
      'bookingCancelWindowHours',
      'partnerRequestExpiryDays',
      'declineWaitDays',
      'joinRequiresApproval',
    ],
    disallowNullValues: const [
      'checkInRadiusMeters',
      'bookingCancelWindowHours',
      'partnerRequestExpiryDays',
      'declineWaitDays',
      'joinRequiresApproval',
    ],
  );
  return GymSettingsDto(
    address: json['address'] as String?,
    phone: json['phone'] as String?,
    description: json['description'] as String?,
    latitude: json['latitude'] as num?,
    longitude: json['longitude'] as num?,
    checkInRadiusMeters: GymSettingsDto._read_checkInRadiusMeters(
      json['checkInRadiusMeters'],
    ),
    bookingCancelWindowHours: GymSettingsDto._read_bookingCancelWindowHours(
      json['bookingCancelWindowHours'],
    ),
    partnerRequestExpiryDays: GymSettingsDto._read_partnerRequestExpiryDays(
      json['partnerRequestExpiryDays'],
    ),
    declineWaitDays: GymSettingsDto._read_declineWaitDays(
      json['declineWaitDays'],
    ),
    joinRequiresApproval: json['joinRequiresApproval'] as bool,
    additionalProperties:
        GymSettingsDto._extras(json, 'additionalProperties') == null
        ? const {}
        : GymSettingsDto._readExtras(
            GymSettingsDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$GymSettingsDtoToJson(
  GymSettingsDto instance,
) => <String, dynamic>{
  'address': instance.address,
  'phone': instance.phone,
  'description': instance.description,
  'latitude': instance.latitude,
  'longitude': instance.longitude,
  'checkInRadiusMeters': ?GymSettingsDto._write_checkInRadiusMeters(
    instance.checkInRadiusMeters,
  ),
  'bookingCancelWindowHours': ?GymSettingsDto._write_bookingCancelWindowHours(
    instance.bookingCancelWindowHours,
  ),
  'partnerRequestExpiryDays': ?GymSettingsDto._write_partnerRequestExpiryDays(
    instance.partnerRequestExpiryDays,
  ),
  'declineWaitDays': ?GymSettingsDto._write_declineWaitDays(
    instance.declineWaitDays,
  ),
  'joinRequiresApproval': instance.joinRequiresApproval,
};
