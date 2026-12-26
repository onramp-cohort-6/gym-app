// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_gym_settings_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdateGymSettingsRequest _$UpdateGymSettingsRequestFromJson(
  Map<String, dynamic> json,
) {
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
  return UpdateGymSettingsRequest(
    address: json['address'] as String?,
    phone: json['phone'] as String?,
    description: json['description'] as String?,
    latitude: json['latitude'] as num?,
    longitude: json['longitude'] as num?,
    checkInRadiusMeters: UpdateGymSettingsRequest._read_checkInRadiusMeters(
      json['checkInRadiusMeters'],
    ),
    bookingCancelWindowHours:
        UpdateGymSettingsRequest._read_bookingCancelWindowHours(
          json['bookingCancelWindowHours'],
        ),
    partnerRequestExpiryDays:
        UpdateGymSettingsRequest._read_partnerRequestExpiryDays(
          json['partnerRequestExpiryDays'],
        ),
    declineWaitDays: UpdateGymSettingsRequest._read_declineWaitDays(
      json['declineWaitDays'],
    ),
    joinRequiresApproval: json['joinRequiresApproval'] as bool,
    additionalProperties:
        UpdateGymSettingsRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : UpdateGymSettingsRequest._readExtras(
            UpdateGymSettingsRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdateGymSettingsRequestToJson(
  UpdateGymSettingsRequest instance,
) => <String, dynamic>{
  'address': instance.address,
  'phone': instance.phone,
  'description': instance.description,
  'latitude': instance.latitude,
  'longitude': instance.longitude,
  'checkInRadiusMeters': ?UpdateGymSettingsRequest._write_checkInRadiusMeters(
    instance.checkInRadiusMeters,
  ),
  'bookingCancelWindowHours':
      ?UpdateGymSettingsRequest._write_bookingCancelWindowHours(
        instance.bookingCancelWindowHours,
      ),
  'partnerRequestExpiryDays':
      ?UpdateGymSettingsRequest._write_partnerRequestExpiryDays(
        instance.partnerRequestExpiryDays,
      ),
  'declineWaitDays': ?UpdateGymSettingsRequest._write_declineWaitDays(
    instance.declineWaitDays,
  ),
  'joinRequiresApproval': instance.joinRequiresApproval,
};
