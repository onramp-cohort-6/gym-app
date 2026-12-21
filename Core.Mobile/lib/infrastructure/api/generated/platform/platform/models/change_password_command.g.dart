// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'change_password_command.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ChangePasswordCommand _$ChangePasswordCommandFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['currentPassword', 'newPassword'],
    disallowNullValues: const ['currentPassword', 'newPassword'],
  );
  return ChangePasswordCommand(
    currentPassword: json['currentPassword'] as String,
    newPassword: json['newPassword'] as String,
    additionalProperties:
        ChangePasswordCommand._extras(json, 'additionalProperties') == null
        ? const {}
        : ChangePasswordCommand._readExtras(
            ChangePasswordCommand._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ChangePasswordCommandToJson(
  ChangePasswordCommand instance,
) => <String, dynamic>{
  'currentPassword': instance.currentPassword,
  'newPassword': instance.newPassword,
};
