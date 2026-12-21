// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'join_preview_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

JoinPreviewDto _$JoinPreviewDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'gymName',
      'logoUrl',
      'address',
      'description',
      'codeKind',
      'requiresApproval',
    ],
    disallowNullValues: const ['gymName', 'codeKind', 'requiresApproval'],
  );
  return JoinPreviewDto(
    gymName: json['gymName'] as String,
    logoUrl: json['logoUrl'] as String?,
    address: json['address'] as String?,
    description: json['description'] as String?,
    codeKind: JoinPreviewDto._read_codeKind(json['codeKind']),
    requiresApproval: json['requiresApproval'] as bool,
    additionalProperties:
        JoinPreviewDto._extras(json, 'additionalProperties') == null
        ? const {}
        : JoinPreviewDto._readExtras(
            JoinPreviewDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$JoinPreviewDtoToJson(JoinPreviewDto instance) =>
    <String, dynamic>{
      'gymName': instance.gymName,
      'logoUrl': instance.logoUrl,
      'address': instance.address,
      'description': instance.description,
      'codeKind': ?JoinPreviewDto._write_codeKind(instance.codeKind),
      'requiresApproval': instance.requiresApproval,
    };
