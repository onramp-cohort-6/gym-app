// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'comeback_case_dto.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ComebackCaseDto _$ComebackCaseDtoFromJson(Map<String, dynamic> json) {
  $checkKeys(
    json,
    requiredKeys: const [
      'id',
      'member',
      'ruleName',
      'detectedAt',
      'lastCheckInDate',
      'daysInactive',
      'status',
      'studyGroup',
      'approvedByName',
      'approvedAt',
      'trackingEndsAt',
      'returned',
    ],
    disallowNullValues: const [
      'id',
      'member',
      'ruleName',
      'detectedAt',
      'lastCheckInDate',
      'daysInactive',
      'status',
      'returned',
    ],
  );
  return ComebackCaseDto(
    id: json['id'] as String,
    member: MemberRef.fromJson(json['member'] as Map<String, dynamic>),
    ruleName: json['ruleName'] as String,
    detectedAt: json['detectedAt'] as String,
    lastCheckInDate: json['lastCheckInDate'] as String,
    daysInactive: ComebackCaseDto._read_daysInactive(json['daysInactive']),
    status: ComebackCaseDto._read_status(json['status']),
    studyGroup: ComebackCaseDto._read_studyGroup(json['studyGroup']),
    approvedByName: json['approvedByName'] as String?,
    approvedAt: json['approvedAt'] as String?,
    trackingEndsAt: json['trackingEndsAt'] as String?,
    returned: json['returned'] as bool,
    additionalProperties:
        ComebackCaseDto._extras(json, 'additionalProperties') == null
        ? const {}
        : ComebackCaseDto._readExtras(
            ComebackCaseDto._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ComebackCaseDtoToJson(
  ComebackCaseDto instance,
) => <String, dynamic>{
  'id': instance.id,
  'member': instance.member.toJson(),
  'ruleName': instance.ruleName,
  'detectedAt': instance.detectedAt,
  'lastCheckInDate': instance.lastCheckInDate,
  'daysInactive': ?ComebackCaseDto._write_daysInactive(instance.daysInactive),
  'status': ?ComebackCaseDto._write_status(instance.status),
  'studyGroup': ComebackCaseDto._write_studyGroup(instance.studyGroup),
  'approvedByName': instance.approvedByName,
  'approvedAt': instance.approvedAt,
  'trackingEndsAt': instance.trackingEndsAt,
  'returned': instance.returned,
};
