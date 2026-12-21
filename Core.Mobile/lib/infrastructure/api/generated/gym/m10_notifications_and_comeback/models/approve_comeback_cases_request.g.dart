// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'approve_comeback_cases_request.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ApproveComebackCasesRequest _$ApproveComebackCasesRequestFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const ['caseIds', 'message'],
    disallowNullValues: const ['caseIds'],
  );
  return ApproveComebackCasesRequest(
    caseIds: (json['caseIds'] as List<dynamic>)
        .map((e) => e as String)
        .toList(),
    message: json['message'] as String?,
    additionalProperties:
        ApproveComebackCasesRequest._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : ApproveComebackCasesRequest._readExtras(
            ApproveComebackCasesRequest._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$ApproveComebackCasesRequestToJson(
  ApproveComebackCasesRequest instance,
) => <String, dynamic>{
  'caseIds': instance.caseIds,
  'message': instance.message,
};
