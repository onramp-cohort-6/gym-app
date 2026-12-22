// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'comeback_rejection_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ComebackRejectionDto _$ComebackRejectionDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['rejected'],
    disallowNullValues: const ['rejected'],
  );
  return ComebackRejectionDto(
    rejected: ComebackRejectionDto._read_rejected(json['rejected']),
    additionalProperties:
        ComebackRejectionDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ComebackRejectionDto._readExtras(
            ComebackRejectionDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ComebackRejectionDtoToJson(
  ComebackRejectionDto instance,
) => <String, dynamic>{
  'rejected': ?ComebackRejectionDto._write_rejected(instance.rejected),
};
