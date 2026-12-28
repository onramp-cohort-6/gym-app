import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import {
    MAX_PAGE_SIZE,
    fetchAllPages,
    pageQuery,
    toPagedResult,
} from './utils/paging'
import type { PageParams, PagedResult } from './utils/paging'
import type {
    IWorkspace,
    IWorkspaceAdminSummary,
} from '@/domain/interfaces/IWorkspace'

/**
 * GET /workspaces wire shape — `admins` may be omitted, so toWorkspace()
 * fills it in.
 */
interface WorkspaceWire {
    id: string
    name: string
    isActive: boolean
    isSuspended?: boolean
    suspendedAt?: string | null
    suspensionReason?: string | null
    admins?: IWorkspaceAdminSummary[]
}

function toWorkspace(wire: WorkspaceWire): IWorkspace {
    return {
        id: wire.id,
        name: wire.name,
        isActive: wire.isActive,
        isSuspended: wire.isSuspended ?? false,
        suspendedAt: wire.suspendedAt ?? null,
        suspensionReason: wire.suspensionReason ?? null,
        admins: wire.admins ?? [],
    }
}

/** One page of workspaces (all of them for a platform admin, the caller's own otherwise); `search` matches name or display name. */
export async function apiGetWorkspacesPage(params: PageParams = {}) {
    const raw = await apiClient.get<PagedResult<WorkspaceWire>>(
        `${endpointConfig.workspaces}${pageQuery(params)}`,
    )
    const result = handleResponse<ApiResponse<PagedResult<WorkspaceWire>>>(raw)
    return { ...result, data: toPagedResult(result.data, toWorkspace) }
}

/** Every workspace the caller can list, read page by page (for pickers and filters that need the whole set). */
export async function apiGetWorkspaces() {
    const data = await fetchAllPages(async (page) => {
        const res = await apiGetWorkspacesPage({
            page,
            pageSize: MAX_PAGE_SIZE,
        })
        return res.data
    })
    return { data }
}

/** Matches `WorkspaceMembershipResponse` (`GetMyWorkspacesQuery.cs`). */
export interface WorkspaceMembership {
    workspaceId: string
    workspaceName: string
    roleId: string
    roleName: string
    roleLevel: number
    isCurrent: boolean
    isWorkspaceActive: boolean
    /** True when the person could open the staff dashboard in this gym (a platform admin, or a role with `dashboard.access` in a gym). */
    hasDashboardAccess: boolean
    /** `WORKSPACE_KIND`: Personal (made by signing up) or Managed (made by the platform admin). */
    kind: number
    /** Branding (Phase 11): null until a workspace admin sets it. */
    displayName?: string | null
    logoUrl?: string | null
    timeZone?: string | null
    currency?: string | null
    /** `Pending` while a gym that needs approval has not decided the member's join request yet; `Active` otherwise. */
    membershipStatus?: 'Pending' | 'Active'
}

/** Matches `WorkspaceSettingsResponse` (`GetWorkspaceSettingsQuery.cs`) — the session workspace's branding. */
export interface WorkspaceSettings {
    workspaceId: string
    name: string
    displayName: string | null
    logoUrl: string | null
    /** IANA time zone id, for example `Asia/Beirut`. */
    timeZone: string | null
    /** ISO 4217 currency code, for example `USD`. */
    currency: string | null
}

export interface UpdateWorkspaceSettingsInput {
    displayName: string | null
    timeZone: string | null
    currency: string | null
}

/** Phase 11 — settings of the caller's session workspace (workspace admin only). */
export async function apiGetMyWorkspaceSettings() {
    const raw = await apiClient.get<WorkspaceSettings>(
        endpointConfig.workspaceMySettings,
    )
    return handleResponse<ApiResponse<WorkspaceSettings>>(raw)
}

/** Replaces display name, time zone and currency; a blank value clears that setting. */
export async function apiUpdateMyWorkspaceSettings(
    input: UpdateWorkspaceSettingsInput,
) {
    const raw = await apiClient.put<WorkspaceSettings>(
        endpointConfig.workspaceMySettings,
        input,
    )
    return handleResponse<ApiResponse<WorkspaceSettings>>(raw)
}

/** Uploads the session workspace's logo; resolves to the stored logo URL. */
export async function apiUploadMyWorkspaceLogo(file: File) {
    const form = new FormData()
    form.append('file', file)
    const raw = await apiClient.sendFormData<string>(
        'POST',
        endpointConfig.workspaceMyLogo,
        form,
    )
    return handleResponse<ApiResponse<string>>(raw)
}

export async function apiDeleteMyWorkspaceLogo() {
    const raw = await apiClient.del<null>(endpointConfig.workspaceMyLogo)
    return handleResponse<ApiResponse<null>>(raw)
}

/**
 * The gyms and workspaces the signed-in person can enter. The route also lists a gym whose join request still waits
 * (`membershipStatus` Pending, for the member app); the staff site cannot enter it, so it is left out here.
 */
export async function apiGetMyWorkspaces() {
    const raw = await apiClient.get<WorkspaceMembership[]>(
        endpointConfig.myWorkspaces,
    )
    const result = handleResponse<ApiResponse<WorkspaceMembership[]>>(raw)
    return {
        ...result,
        data: result.data?.filter((w) => w.membershipStatus !== 'Pending'),
    }
}

/**
 * Verifies membership via the refresh-token cookie (same trust model as a normal token
 * refresh) and mints a token scoped to `workspaceId` — see `SwitchWorkspaceCommand.cs`.
 */
export async function apiSwitchWorkspace(workspaceId: string) {
    const raw = await apiClient.post<{ accessToken: string }>(
        endpointConfig.switchWorkspace,
        { workspaceId },
    )
    return handleResponse<ApiResponse<{ accessToken: string }>>(raw)
}

export interface CreateWorkspaceResult {
    workspaceId: string
    workspaceName: string
    roleId: string
    roleName: string
}

/**
 * Self-service workspace creation (Phase 20) — any authenticated user can spin up a brand-new,
 * standalone workspace and becomes its sole Admin member. See `CreateWorkspaceCommand.cs`.
 * Does not switch the caller into it — the create page decides whether to call
 * `apiSwitchWorkspace` with the returned id.
 */
export async function apiCreateWorkspace(name: string) {
    const raw = await apiClient.post<CreateWorkspaceResult>(
        endpointConfig.workspaces,
        { name },
    )
    return handleResponse<ApiResponse<CreateWorkspaceResult>>(raw)
}

export interface AddWorkspaceMemberResult {
    userId: string
    userEmail: string
    workspaceId: string
    roleId: string
    roleName: string
}

/**
 * Adds an existing account (by email) to a workspace with the given role — see
 * `AddWorkspaceMemberCommand.cs`. There is no invite-a-new-person path yet (Phase 20);
 * the email must already belong to a real account.
 */
export async function apiAddWorkspaceMember(
    workspaceId: string,
    email: string,
    roleId: string,
) {
    const raw = await apiClient.post<AddWorkspaceMemberResult>(
        `${endpointConfig.workspaces}/${workspaceId}/members`,
        { email, roleId },
    )
    return handleResponse<ApiResponse<AddWorkspaceMemberResult>>(raw)
}

/** Rename a workspace — see `UpdateWorkspaceCommand.cs`. */
export async function apiUpdateWorkspace(workspaceId: string, name: string) {
    const raw = await apiClient.put<null>(
        `${endpointConfig.workspaces}/${workspaceId}`,
        { name },
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/**
 * Platform admin only: suspend a workspace directly — see `SuspendWorkspaceCommand.cs`.
 * Members are refused like those of an inactive workspace; data stays intact.
 */
export async function apiSuspendWorkspace(
    workspaceId: string,
    reason?: string,
) {
    const raw = await apiClient.post<null>(
        endpointConfig.workspaceSuspend(workspaceId),
        { reason: reason?.trim() ? reason.trim() : null },
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Platform admin only: lift a direct suspension — see `ReactivateWorkspaceCommand.cs`. */
export async function apiReactivateWorkspace(workspaceId: string) {
    const raw = await apiClient.post<null>(
        endpointConfig.workspaceReactivate(workspaceId),
        {},
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Permanently delete a workspace — see `DeleteWorkspaceCommand.cs`. */
export async function apiDeleteWorkspace(workspaceId: string) {
    const raw = await apiClient.del<null>(
        `${endpointConfig.workspaces}/${workspaceId}`,
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Leave a workspace you're a member of — see `LeaveWorkspaceCommand.cs`. */
export async function apiLeaveWorkspace(workspaceId: string) {
    const raw = await apiClient.post<null>(
        `${endpointConfig.workspaces}/${workspaceId}/leave`,
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Matches `WorkspaceRoleResponse` (`GetWorkspaceAssignableRolesQuery.cs`) — every
 * non-SuperAdmin role assignable *within a specific workspace* (Admin included). This is the
 * only assignable-roles source now, so any role picker scopes by workspace first. */
export interface WorkspaceRole {
    id: string
    name: string
    level: number
}

/** Every role assignable within the workspace, read page by page (a role picker needs the whole set). */
export async function apiGetWorkspaceAssignableRoles(workspaceId: string) {
    const data = await fetchAllPages(async (page) => {
        const raw = await apiClient.get<PagedResult<WorkspaceRole>>(
            `${endpointConfig.workspaces}/${workspaceId}/assignable-roles${pageQuery({ page, pageSize: MAX_PAGE_SIZE })}`,
        )
        const result =
            handleResponse<ApiResponse<PagedResult<WorkspaceRole>>>(raw)
        return toPagedResult(result.data, (role: WorkspaceRole) => role)
    })
    return { data }
}

/** Matches `WorkspaceMemberResponse` (`GetWorkspaceMembersQuery.cs`). */
export interface WorkspaceMember {
    userId: string
    email: string
    firstName: string | null
    lastName: string | null
    roleId: string
    roleName: string
    roleLevel: number
    isActive: boolean
    joinedAt: string
}

/** One page of the workspace's members (workspace admin or platform admin); `search` matches email, username or name. */
export async function apiGetWorkspaceMembers(
    workspaceId: string,
    params: PageParams = {},
) {
    const raw = await apiClient.get<PagedResult<WorkspaceMember>>(
        `${endpointConfig.workspaces}/${workspaceId}/members${pageQuery(params)}`,
    )
    const result =
        handleResponse<ApiResponse<PagedResult<WorkspaceMember>>>(raw)
    return {
        ...result,
        data: toPagedResult(result.data, (member: WorkspaceMember) => member),
    }
}

export async function apiUpdateWorkspaceMemberRole(
    workspaceId: string,
    userId: string,
    roleId: string,
) {
    const raw = await apiClient.put<null>(
        `${endpointConfig.workspaces}/${workspaceId}/members/${userId}`,
        { roleId },
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export async function apiRemoveWorkspaceMember(
    workspaceId: string,
    userId: string,
) {
    const raw = await apiClient.del<null>(
        `${endpointConfig.workspaces}/${workspaceId}/members/${userId}`,
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export interface InviteWorkspaceMemberResult {
    wasExistingAccount: boolean
    userId: string | null
    email: string
    roleId: string
    roleName: string
}

/**
 * "As a normal user, invite people who don't have an account yet" — adds an existing account
 * immediately, or emails a real accept-invite link for a genuinely new address. See
 * `InviteWorkspaceMemberCommand.cs`.
 */
export async function apiInviteWorkspaceMember(
    workspaceId: string,
    email: string,
    roleId: string,
) {
    const raw = await apiClient.post<InviteWorkspaceMemberResult>(
        `${endpointConfig.workspaces}/${workspaceId}/invites`,
        { email, roleId },
    )
    return handleResponse<ApiResponse<InviteWorkspaceMemberResult>>(raw)
}

/** One open (not yet accepted) invitation — GET /workspaces/{id}/invites. `status` is `Pending` or `Expired`;
 *  the dates arrive in the backend's `ddMMyyyy HH:mm:ss` format (use `parseApiDate`). */
export interface WorkspaceInviteSummary {
    id: string
    email: string
    roleId: string
    roleName: string
    invitedByUserId: string
    invitedByName: string | null
    createdAt: string
    lastSentAt: string
    expiresAt: string
    status: 'Pending' | 'Expired'
}

/** Phase 12 — the workspace's open invites (workspace admin or platform admin). */
export async function apiGetWorkspaceInvites(
    workspaceId: string,
    params: PageParams = {},
) {
    const raw = await apiClient.get<PagedResult<WorkspaceInviteSummary>>(
        `${endpointConfig.workspaceInvites(workspaceId)}${pageQuery(params)}`,
    )
    const result =
        handleResponse<ApiResponse<PagedResult<WorkspaceInviteSummary>>>(raw)
    return {
        ...result,
        data: toPagedResult(
            result.data,
            (invite: WorkspaceInviteSummary) => invite,
        ),
    }
}

export interface ResendWorkspaceInviteResult {
    id: string
    email: string
    expiresAt: string
}

/** Sends an open invite again: new link, fresh 7-day expiry; the old link stops working. */
export async function apiResendWorkspaceInvite(
    workspaceId: string,
    inviteId: string,
) {
    const raw = await apiClient.post<ResendWorkspaceInviteResult>(
        endpointConfig.workspaceInviteResend(workspaceId, inviteId),
    )
    return handleResponse<ApiResponse<ResendWorkspaceInviteResult>>(raw)
}

/** Revokes an open invite; its link stops working. */
export async function apiRevokeWorkspaceInvite(
    workspaceId: string,
    inviteId: string,
) {
    const raw = await apiClient.del<null>(
        endpointConfig.workspaceInviteById(workspaceId, inviteId),
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export interface WorkspaceInvitePreview {
    email: string
    workspaceName: string
    roleName: string
}

/** Public — renders the accept-invite page before asking for a name/password. */
export async function apiGetWorkspaceInvite(token: string) {
    const raw = await apiClient.get<WorkspaceInvitePreview>(
        endpointConfig.workspaceInvite(token),
    )
    return handleResponse<ApiResponse<WorkspaceInvitePreview>>(raw)
}

/** Public — accepts an invite, creating a new account (or attaching to an existing one if it
 * was created separately in the meantime). See `AcceptWorkspaceInviteCommand.cs`. */
export async function apiAcceptWorkspaceInvite(
    token: string,
    body: { firstName?: string; lastName?: string; password?: string },
) {
    const raw = await apiClient.post<string>(
        `${endpointConfig.workspaceInvite(token)}/accept`,
        body,
    )
    return handleResponse<ApiResponse<string>>(raw)
}

/** SuperAdmin-only — "click on any user, see his workspaces and role in each". Same response
 * shape as {@link apiGetMyWorkspaces}. See `GetUserWorkspacesQuery.cs`. */
export async function apiGetUserWorkspaces(userId: string) {
    const raw = await apiClient.get<WorkspaceMembership[]>(
        endpointConfig.userWorkspaces(userId),
    )
    return handleResponse<ApiResponse<WorkspaceMembership[]>>(raw)
}
