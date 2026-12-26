// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'base_response_of_i_read_only_list_of_workspace_membership_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponse
_$BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponseFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(json, disallowNullValues: const ['status']);
  return BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponse(
    payload: (json['payload'] as List<dynamic>?)
        ?.map(
          (e) =>
              WorkspaceMembershipResponse.fromJson(e as Map<String, dynamic>),
        )
        .toList(),
    status: json['status'] as bool?,
    message: json['message'] as String?,
    errors: (json['errors'] as Map<String, dynamic>?)?.map(
      (k, e) =>
          MapEntry(k, (e as List<dynamic>).map((e) => e as String).toList()),
    ),
    code: json['code'] as String?,
    additionalProperties:
        BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponse._extras(
              json,
              'additionalProperties',
            ) ==
            null
        ? const {}
        : BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponse._readExtras(
            BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponse._extras(
              json,
              'additionalProperties',
            ),
          ),
  );
}

Map<String, dynamic>
_$BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponseToJson(
  BaseResponseOfIReadOnlyListOfWorkspaceMembershipResponse instance,
) => <String, dynamic>{
  'payload': ?instance.payload?.map((e) => e.toJson()).toList(),
  'status': ?instance.status,
  'message': ?instance.message,
  'errors': ?instance.errors,
  'code': ?instance.code,
};
