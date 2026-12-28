// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'verify_email_code_command.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

VerifyEmailCodeCommand _$VerifyEmailCodeCommandFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, requiredKeys: const ['code']);
  return VerifyEmailCodeCommand(
    code: json['code'] as String?,
    additionalProperties:
        VerifyEmailCodeCommand._extras(json, 'additionalProperties') == null
        ? const {}
        : VerifyEmailCodeCommand._readExtras(
            VerifyEmailCodeCommand._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$VerifyEmailCodeCommandToJson(
  VerifyEmailCodeCommand instance,
) => <String, dynamic>{'code': instance.code};
