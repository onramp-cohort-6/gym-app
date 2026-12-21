// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'set_content_hidden_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

SetContentHiddenRequest _$SetContentHiddenRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['hide'],
    disallowNullValues: const ['hide'],
  );
  return SetContentHiddenRequest(
    hide2: json['hide'] as bool,
    additionalProperties:
        SetContentHiddenRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : SetContentHiddenRequest._readExtras(
            SetContentHiddenRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$SetContentHiddenRequestToJson(
  SetContentHiddenRequest instance,
) => <String, dynamic>{'hide': instance.hide2};
