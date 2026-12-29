import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M1 Identity and gyms: the staff side of the session gym (settings, members, join requests, dashboard).
 * Every route acts on the session gym; no gym id is sent. Member-app routes (`/me/...`, join, leave) are not
 * here.
 */

export type GymSettingsDto = GymSchema<'GymSettingsDto'>
export type UpdateGymSettingsRequest = GymSchema<'UpdateGymSettingsRequest'>
export type GymMemberStatus = GymSchema<'GymMemberStatus'>
export type GymMemberRowDto = GymSchema<'GymMemberRowDto'>
export type GymMemberDetailDto = GymSchema<'GymMemberDetailDto'>
export type MemberLookupDto = GymSchema<'MemberLookupDto'>
export type MemberProfileDto = GymSchema<'MemberProfileDto'>
export type JoinRequestRowDto = GymSchema<'JoinRequestRowDto'>
export type JoinDecisionDto = GymSchema<'JoinDecisionDto'>
export type BlockedPersonDto = GymSchema<'BlockedPersonDto'>
export type MemberRemovedDto = GymSchema<'MemberRemovedDto'>
export type ContentHiddenDto = GymSchema<'ContentHiddenDto'>
export type GymDashboardDto = GymSchema<'GymDashboardDto'>
export type JoinCodeDto = GymSchema<'JoinCodeDto'>
export type StaffShortcutsDto = GymSchema<'StaffShortcutsDto'>

export type GymMembersQuery = GymQuery<'get', '/api/v1/gyms/mine/members'>
export type JoinRequestsQuery = GymQuery<
    'get',
    '/api/v1/gyms/mine/join-requests'
>
export type BlockedPeopleQuery = GymQuery<'get', '/api/v1/gyms/mine/blocks'>

export function apiGetGymSettings(): Promise<GymSettingsDto> {
    return call('get', '/api/v1/gyms/mine/settings')
}

export function apiUpdateGymSettings(
    body: UpdateGymSettingsRequest,
): Promise<GymSettingsDto> {
    return call('put', '/api/v1/gyms/mine/settings', { body })
}

export function apiGetGymDashboard(): Promise<GymDashboardDto> {
    return call('get', '/api/v1/gyms/mine/dashboard')
}

export function apiGetStaffShortcuts(): Promise<StaffShortcutsDto> {
    return call('get', '/api/v1/staff/shortcuts')
}

/** Replaces the join code; the old one stops working at once. */
export function apiRegenerateJoinCode(): Promise<JoinCodeDto> {
    return call('post', '/api/v1/Gyms/mine/join-code/regenerate')
}

export function apiGetGymMembers(
    query: GymMembersQuery = {},
): Promise<PagedResult<GymMemberRowDto>> {
    return call('get', '/api/v1/gyms/mine/members', { query })
}

/** Quick search for pickers (name, email, phone). */
export async function apiLookupGymMembers(
    search: string,
): Promise<MemberLookupDto[]> {
    const result = await call('get', '/api/v1/gyms/mine/members/lookup', {
        query: { search },
    })
    return result.items
}

export function apiGetGymMember(userId: string): Promise<GymMemberDetailDto> {
    return call('get', '/api/v1/gyms/mine/members/{userId}', {
        params: { userId },
    })
}

export function apiGetMemberProfile(userId: string): Promise<MemberProfileDto> {
    return call('get', '/api/v1/gyms/mine/members/{userId}/profile', {
        params: { userId },
    })
}

/** Hides (or shows again) everything the member posted in this gym. */
export function apiSetMemberContentHidden(
    userId: string,
    hide: boolean,
): Promise<ContentHiddenDto> {
    return call('put', '/api/v1/gyms/mine/members/{userId}/content-hidden', {
        params: { userId },
        body: { hide },
    })
}

export function apiGetJoinRequests(
    query: JoinRequestsQuery = {},
): Promise<PagedResult<JoinRequestRowDto>> {
    return call('get', '/api/v1/gyms/mine/join-requests', { query })
}

export function apiApproveJoinRequest(
    userId: string,
): Promise<JoinDecisionDto> {
    return call('post', '/api/v1/gyms/mine/members/{userId}/approve', {
        params: { userId },
    })
}

export function apiRejectJoinRequest(
    userId: string,
    reason: string | null = null,
): Promise<JoinDecisionDto> {
    return call('post', '/api/v1/gyms/mine/members/{userId}/reject', {
        params: { userId },
        body: { reason },
    })
}

export function apiGetBlockedPeople(
    query: BlockedPeopleQuery = {},
): Promise<PagedResult<BlockedPersonDto>> {
    return call('get', '/api/v1/gyms/mine/blocks', { query })
}

/** Also rejects the person's waiting request. They are not told. Repeating it changes nothing. */
export function apiBlockPerson(userId: string): Promise<void> {
    return call('put', '/api/v1/gyms/mine/blocks/{userId}', {
        params: { userId },
    })
}

export function apiUnblockPerson(userId: string): Promise<void> {
    return call('delete', '/api/v1/gyms/mine/blocks/{userId}', {
        params: { userId },
    })
}

export function apiRemoveGymMember(
    userId: string,
    hideContent = false,
): Promise<MemberRemovedDto> {
    return call('post', '/api/v1/gyms/mine/members/{userId}/remove', {
        params: { userId },
        body: { hideContent },
    })
}
