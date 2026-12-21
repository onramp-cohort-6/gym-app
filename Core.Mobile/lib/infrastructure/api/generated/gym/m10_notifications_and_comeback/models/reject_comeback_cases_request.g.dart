// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'reject_comeback_cases_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

RejectComebackCasesRequest _$RejectComebackCasesRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['caseIds'],
    disallowNullValues: const ['caseIds'],
  );
  return RejectComebackCasesRequest(
    caseIds: (json['caseIds'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    additionalProperties:
        RejectComebackCasesRequest._extras(json, 'additionalProperties') == null
        ? const {}
        : RejectComebackCasesRequest._readExtras(
            RejectComebackCasesRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$RejectComebackCasesRequestToJson(
  RejectComebackCasesRequest instance,
) => <String, dynamic>{'caseIds': instance.caseIds};
