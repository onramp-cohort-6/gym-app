// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'update_preferences_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

UpdatePreferencesRequest _$UpdatePreferencesRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'lookingForPartner',
      'showOnLeaderboard',
      'pushEnabled',
      'inAppEnabled',
    ],
  );
  return UpdatePreferencesRequest(
    lookingForPartner: json['lookingForPartner'] as bool?,
    showOnLeaderboard: json['showOnLeaderboard'] as bool?,
    pushEnabled: json['pushEnabled'] as bool?,
    inAppEnabled: json['inAppEnabled'] as bool?,
    additionalProperties:
        UpdatePreferencesRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : UpdatePreferencesRequest._readExtras(
            UpdatePreferencesRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$UpdatePreferencesRequestToJson(
  UpdatePreferencesRequest instance,
) => <String, dynamic>{
  'lookingForPartner': instance.lookingForPartner,
  'showOnLeaderboard': instance.showOnLeaderboard,
  'pushEnabled': instance.pushEnabled,
  'inAppEnabled': instance.inAppEnabled,
};
