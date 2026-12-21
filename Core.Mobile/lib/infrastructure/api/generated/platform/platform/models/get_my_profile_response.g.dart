// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'get_my_profile_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

GetMyProfileResponse _$GetMyProfileResponseFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'firstName',
      'lastName',
      'email',
      'birthday',
      'phoneNumber',
      'address',
      'postcode',
      'city',
      'country',
      'img',
      'gender',
    ],
    disallowNullValues: const [
      'firstName',
      'lastName',
      'birthday',
      'phoneNumber',
      'address',
      'postcode',
      'city',
      'country',
      'img',
    ],
  );
  return GetMyProfileResponse(
    firstName: json['firstName'] as String,
    lastName: json['lastName'] as String,
    email: json['email'] as String?,
    birthday: json['birthday'] as String,
    phoneNumber: json['phoneNumber'] as String,
    address: json['address'] as String,
    postcode: json['postcode'] as String,
    city: json['city'] as String,
    country: json['country'] as String,
    img: json['img'] as String,
    gender: GetMyProfileResponse._read_gender(json['gender']),
    additionalProperties:
        GetMyProfileResponse._extras(json, 'additionalProperties') == null
        ? const {}
        : GetMyProfileResponse._readExtras(
            GetMyProfileResponse._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$GetMyProfileResponseToJson(
  GetMyProfileResponse instance,
) => <String, dynamic>{
  'firstName': instance.firstName,
  'lastName': instance.lastName,
  'email': instance.email,
  'birthday': instance.birthday,
  'phoneNumber': instance.phoneNumber,
  'address': instance.address,
  'postcode': instance.postcode,
  'city': instance.city,
  'country': instance.country,
  'img': instance.img,
  'gender': GetMyProfileResponse._write_gender(instance.gender),
};
