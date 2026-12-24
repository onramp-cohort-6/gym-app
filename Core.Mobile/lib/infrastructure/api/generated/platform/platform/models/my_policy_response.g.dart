// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'my_policy_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

MyPolicyResponse _$MyPolicyResponseFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['capabilities', 'mfaChannels'],
    disallowNullValues: const [
      'capabilities',
      'mfaChannels',
      'mustVerifyEmail',
      'setupRequired',
    ],
  );
  return MyPolicyResponse(
    capabilities: Map<String, bool>.from(json['capabilities'] as Map),
    mfaChannels: (json['mfaChannels'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    mfaChannelRetiring: json['mfaChannelRetiring'] == null
        ? null
        : MfaChannelRetiringDto.fromJson(
            json['mfaChannelRetiring'] as Map<String, dynamic>,
          ),
    mustVerifyEmail:
        MyPolicyResponse._presentValue(json, 'mustVerifyEmail') == null
        ? false
        : MyPolicyResponse._read_mustVerifyEmail(
            MyPolicyResponse._presentValue(json, 'mustVerifyEmail') as Object,
          ),
    features: (json['features'] as List<dynamic>?)
        ?.map((e) => e as String)
        .toList(),
    setupRequired: MyPolicyResponse._presentValue(json, 'setupRequired') == null
        ? false
        : MyPolicyResponse._read_setupRequired(
            MyPolicyResponse._presentValue(json, 'setupRequired') as Object,
          ),
    additionalProperties:
        MyPolicyResponse._extras(json, 'additionalProperties') == null
        ? const {}
        : MyPolicyResponse._readExtras(
            MyPolicyResponse._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$MyPolicyResponseToJson(MyPolicyResponse instance) =>
    <String, dynamic>{
      'capabilities': instance.capabilities,
      'mfaChannels': instance.mfaChannels,
      'mfaChannelRetiring': ?instance.mfaChannelRetiring?.toJson(),
      'mustVerifyEmail': ?MyPolicyResponse._write_mustVerifyEmail(
        instance.mustVerifyEmail,
      ),
      'features': ?instance.features,
      'setupRequired': ?MyPolicyResponse._write_setupRequired(
        instance.setupRequired,
      ),
    };
