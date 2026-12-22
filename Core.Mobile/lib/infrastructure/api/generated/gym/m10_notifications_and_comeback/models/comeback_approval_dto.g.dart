// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'comeback_approval_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ComebackApprovalDto _$ComebackApprovalDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const ['approved', 'treatment', 'holdout'],
    disallowNullValues: const ['approved', 'treatment', 'holdout'],
  );
  return ComebackApprovalDto(
    approved: ComebackApprovalDto._read_approved(json['approved']),
    treatment: ComebackApprovalDto._read_treatment(json['treatment']),
    holdout: ComebackApprovalDto._read_holdout(json['holdout']),
    additionalProperties:
        ComebackApprovalDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ComebackApprovalDto._readExtras(
            ComebackApprovalDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ComebackApprovalDtoToJson(
  ComebackApprovalDto instance,
) => <String, dynamic>{
  'approved': ?ComebackApprovalDto._write_approved(instance.approved),
  'treatment': ?ComebackApprovalDto._write_treatment(instance.treatment),
  'holdout': ?ComebackApprovalDto._write_holdout(instance.holdout),
};
