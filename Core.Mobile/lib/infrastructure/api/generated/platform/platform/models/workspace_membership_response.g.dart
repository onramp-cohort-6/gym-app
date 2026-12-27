// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'workspace_membership_response.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

WorkspaceMembershipResponse _$WorkspaceMembershipResponseFromJson(
  Map<String, dynamic> json,
) {
  $checkKeys(
    json,
    requiredKeys: const [
      'workspaceId',
      'workspaceName',
      'roleId',
      'roleName',
      'roleLevel',
      'isCurrent',
      'isWorkspaceActive',
      'kind',
      'membershipStatus',
    ],
    disallowNullValues: const [
      'workspaceId',
      'workspaceName',
      'roleId',
      'roleName',
      'roleLevel',
      'isCurrent',
      'isWorkspaceActive',
      'membershipStatus',
      'hasDashboardAccess',
    ],
  );
  return WorkspaceMembershipResponse(
    workspaceId: json['workspaceId'] as String,
    workspaceName: json['workspaceName'] as String,
    roleId: json['roleId'] as String,
    roleName: json['roleName'] as String,
    roleLevel: WorkspaceMembershipResponse._read_roleLevel(json['roleLevel']),
    isCurrent: json['isCurrent'] as bool,
    isWorkspaceActive: json['isWorkspaceActive'] as bool,
    kind: WorkspaceMembershipResponse._read_kind(json['kind']),
    membershipStatus: WorkspaceMembershipResponse._read_membershipStatus(
      json['membershipStatus'],
    ),
    displayName: json['displayName'] as String?,
    logoUrl: json['logoUrl'] as String?,
    timeZone: json['timeZone'] as String?,
    currency: json['currency'] as String?,
    hasDashboardAccess:
        WorkspaceMembershipResponse._presentValue(json, 'hasDashboardAccess') ==
            null
        ? false
        : WorkspaceMembershipResponse._read_hasDashboardAccess(
            WorkspaceMembershipResponse._presentValue(
              json,
              'hasDashboardAccess',
            ) as Object,
          ),
    additionalProperties:
        WorkspaceMembershipResponse._extras(json, 'additionalProperties') ==
            null
        ? const {}
        : WorkspaceMembershipResponse._readExtras(
            WorkspaceMembershipResponse._extras(json, 'additionalProperties'),
          ),
  );
}

Map<String, dynamic> _$WorkspaceMembershipResponseToJson(
  WorkspaceMembershipResponse instance,
) => <String, dynamic>{
  'workspaceId': instance.workspaceId,
  'workspaceName': instance.workspaceName,
  'roleId': instance.roleId,
  'roleName': instance.roleName,
  'roleLevel': ?WorkspaceMembershipResponse._write_roleLevel(
    instance.roleLevel,
  ),
  'isCurrent': instance.isCurrent,
  'isWorkspaceActive': instance.isWorkspaceActive,
  'kind': WorkspaceMembershipResponse._write_kind(instance.kind),
  'membershipStatus': ?WorkspaceMembershipResponse._write_membershipStatus(
    instance.membershipStatus,
  ),
  'displayName': ?instance.displayName,
  'logoUrl': ?instance.logoUrl,
  'timeZone': ?instance.timeZone,
  'currency': ?instance.currency,
  'hasDashboardAccess': ?WorkspaceMembershipResponse._write_hasDashboardAccess(
    instance.hasDashboardAccess,
  ),
};
