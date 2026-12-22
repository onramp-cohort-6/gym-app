// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_my_profile_command.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdateMyProfileCommand _$UpdateMyProfileCommandFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'firstName',
      'lastName',
      'birthday',
      'phoneNumber',
      'address',
      'postcode',
      'city',
      'country',
    ],
  );
  return UpdateMyProfileCommand(
    firstName: json['firstName'] as String?,
    lastName: json['lastName'] as String?,
    birthday: json['birthday'] as String?,
    phoneNumber: json['phoneNumber'] as String?,
    address: json['address'] as String?,
    postcode: json['postcode'] as String?,
    city: json['city'] as String?,
    country: json['country'] as String?,
    gender: !json.containsKey('gender')
        ? null
        : UpdateMyProfileCommand._read_gender(json['gender']),
    additionalProperties:
        UpdateMyProfileCommand._extras(json, 'additionalProperties') == null
        ? const {}
        : UpdateMyProfileCommand._readExtras(
            UpdateMyProfileCommand._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdateMyProfileCommandToJson(
  UpdateMyProfileCommand instance,
) => <String, dynamic>{
  'firstName': instance.firstName,
  'lastName': instance.lastName,
  'birthday': instance.birthday,
  'phoneNumber': instance.phoneNumber,
  'address': instance.address,
  'postcode': instance.postcode,
  'city': instance.city,
  'country': instance.country,
  if (instance.gender case final $value?)
    'gender': UpdateMyProfileCommand._write_gender($value),
};
