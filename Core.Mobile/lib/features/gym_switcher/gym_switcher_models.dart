/// One gym the member belongs to. Shaped like the existing
/// `GET /auth/my-workspaces` answer (`WorkspaceMembershipResponse`).
class GymMembership {
  const GymMembership({
    required this.workspaceId,
    required this.workspaceName,
    required this.roleName,
    required this.isCurrent,
    required this.isWorkspaceActive,
    this.isPendingApproval = false,
    this.displayName,
    this.logoUrl,
  });

  final String workspaceId;
  final String workspaceName;
  final String roleName;

  /// The gym the member's session is in right now.
  final bool isCurrent;

  /// False while the gym is suspended or deactivated: it cannot be entered.
  final bool isWorkspaceActive;
  final String? displayName;
  final String? logoUrl;

  /// Staff have not approved the join request yet: the gym cannot be entered.
  final bool isPendingApproval;

  /// What to show: the gym's display name, else its name.
  String get title => displayName ?? workspaceName;

  GymMembership copyWith({bool? isCurrent}) => GymMembership(
    workspaceId: workspaceId,
    workspaceName: workspaceName,
    roleName: roleName,
    isCurrent: isCurrent ?? this.isCurrent,
    isWorkspaceActive: isWorkspaceActive,
    isPendingApproval: isPendingApproval,
    displayName: displayName,
    logoUrl: logoUrl,
  );
}
