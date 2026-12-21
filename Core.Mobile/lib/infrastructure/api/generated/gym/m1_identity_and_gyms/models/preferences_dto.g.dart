// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'preferences_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PreferencesDto _$PreferencesDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'lookingForPartner',
      'showOnLeaderboard',
      'pushEnabled',
      'inAppEnabled',
    ],
    disallowNullValues: const [
      'lookingForPartner',
      'showOnLeaderboard',
      'pushEnabled',
      'inAppEnabled',
    ],
  );
  return PreferencesDto(
    lookingForPartner: json['lookingForPartner'] as bool,
    showOnLeaderboard: json['showOnLeaderboard'] as bool,
    pushEnabled: json['pushEnabled'] as bool,
    inAppEnabled: json['inAppEnabled'] as bool,
    additionalProperties:
        PreferencesDto._extras(json, 'additionalProperties') == null
        ? const {}
        : PreferencesDto._readExtras(
            PreferencesDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$PreferencesDtoToJson(PreferencesDto instance) =>
    <String, dynamic>{
      'lookingForPartner': instance.lookingForPartner,
      'showOnLeaderboard': instance.showOnLeaderboard,
      'pushEnabled': instance.pushEnabled,
      'inAppEnabled': instance.inAppEnabled,
    };
