import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M2 Memberships: membership plans and member subscriptions of the session gym (staff side). Dates such as
 * `startsOn` are gym-local `ddMMyyyy` strings; convert them with `./dates`.
 */

export type MembershipPlanDto = GymSchema<'MembershipPlanDto'>
export type CreateMembershipPlanRequest =
    GymSchema<'CreateMembershipPlanRequest'>
export type UpdateMembershipPlanRequest =
    GymSchema<'UpdateMembershipPlanRequest'>
export type SubscriptionStatus = GymSchema<'SubscriptionStatus'>
export type SubscriptionDto = GymSchema<'SubscriptionDto'>
export type SubscriptionCreatedDto = GymSchema<'SubscriptionCreatedDto'>
export type CreateSubscriptionRequest = GymSchema<'CreateSubscriptionRequest'>

export type SubscriptionsQuery = GymQuery<'get', '/api/v1/subscriptions'>

export async function apiGetMembershipPlans(): Promise<MembershipPlanDto[]> {
    const result = await call('get', '/api/v1/membership-plans')
    return result.items
}

export function apiCreateMembershipPlan(
    body: CreateMembershipPlanRequest,
): Promise<MembershipPlanDto> {
    return call('post', '/api/v1/membership-plans', { body })
}

export function apiUpdateMembershipPlan(
    id: string,
    body: UpdateMembershipPlanRequest,
): Promise<MembershipPlanDto> {
    return call('put', '/api/v1/membership-plans/{id}', {
        params: { id },
        body,
    })
}

/** Archived plans can no longer be assigned; existing subscriptions keep running. */
export function apiArchiveMembershipPlan(
    id: string,
): Promise<MembershipPlanDto> {
    return call('post', '/api/v1/membership-plans/{id}/archive', {
        params: { id },
    })
}

export function apiGetSubscriptions(
    query: SubscriptionsQuery = {},
): Promise<PagedResult<SubscriptionDto>> {
    return call('get', '/api/v1/subscriptions', { query })
}

export function apiAssignSubscription(
    body: CreateSubscriptionRequest,
): Promise<SubscriptionCreatedDto> {
    return call('post', '/api/v1/subscriptions', { body })
}

export function apiFreezeSubscription(id: string): Promise<SubscriptionDto> {
    return call('post', '/api/v1/subscriptions/{id}/freeze', {
        params: { id },
    })
}

export function apiUnfreezeSubscription(id: string): Promise<SubscriptionDto> {
    return call('post', '/api/v1/subscriptions/{id}/unfreeze', {
        params: { id },
    })
}

export function apiCancelSubscription(id: string): Promise<SubscriptionDto> {
    return call('post', '/api/v1/subscriptions/{id}/cancel', {
        params: { id },
    })
}

export function apiRenewSubscription(
    id: string,
): Promise<SubscriptionCreatedDto> {
    return call('post', '/api/v1/subscriptions/{id}/renew', {
        params: { id },
    })
}
