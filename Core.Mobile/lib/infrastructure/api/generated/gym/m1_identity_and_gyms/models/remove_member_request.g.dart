// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'remove_member_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

RemoveMemberRequest _$RemoveMemberRequestFromJson(Map<String, dynamic> json) {
  $checkKeys(json, requiredKeys: const ['hideContent']);
  return RemoveMemberRequest(
    hideContent: json['hideContent'] as bool?,
    additionalProperties:
        RemoveMemberRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : RemoveMemberRequest._readExtras(
            RemoveMemberRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$RemoveMemberRequestToJson(
  RemoveMemberRequest instance,
) => <String, dynamic>{'hideContent': instance.hideContent};
