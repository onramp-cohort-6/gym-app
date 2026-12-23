import { call } from './call'
import type { GymSchema } from './call'

/**
 * M4 Points, staff side: point rules, double-points windows and manual adjustments. Every route is a contract
 * stub for now (sample data in development, `NotImplementedError` otherwise).
 */

export type PointRuleDto = GymSchema<'PointRuleDto'>
export type UpdatePointRuleRequest = GymSchema<'UpdatePointRuleRequest'>
export type DoublePointsWindowDto = GymSchema<'DoublePointsWindowDto'>
export type SaveDoublePointsWindowRequest =
    GymSchema<'SaveDoublePointsWindowRequest'>
export type MemberPointsDto = GymSchema<'MemberPointsDto'>
export type PointTransactionDto = GymSchema<'PointTransactionDto'>
export type PointsAdjustmentRequest = GymSchema<'PointsAdjustmentRequest'>

export async function apiGetPointRules(): Promise<PointRuleDto[]> {
    const result = await call('get', '/api/v1/point-rules')
    return result.items
}

export function apiUpdatePointRule(
    code: string,
    body: UpdatePointRuleRequest,
): Promise<PointRuleDto> {
    return call('put', '/api/v1/point-rules/{code}', {
        params: { code },
        body,
    })
}

export async function apiGetDoublePointsWindows(): Promise<
    DoublePointsWindowDto[]
> {
    const result = await call('get', '/api/v1/double-points-windows')
    return result.items
}

export function apiCreateDoublePointsWindow(
    body: SaveDoublePointsWindowRequest,
): Promise<DoublePointsWindowDto> {
    return call('post', '/api/v1/double-points-windows', { body })
}

export function apiUpdateDoublePointsWindow(
    id: string,
    body: SaveDoublePointsWindowRequest,
): Promise<DoublePointsWindowDto> {
    return call('put', '/api/v1/double-points-windows/{id}', {
        params: { id },
        body,
    })
}

export async function apiDeleteDoublePointsWindow(id: string): Promise<void> {
    await call('delete', '/api/v1/double-points-windows/{id}', {
        params: { id },
    })
}

export function apiGetMemberPoints(
    userId: string,
    cursor?: string,
): Promise<MemberPointsDto> {
    return call('get', '/api/v1/gyms/mine/members/{userId}/points', {
        params: { userId },
        query: { cursor },
    })
}

/** `idempotencyKey` stays the same when the same adjustment is retried, so it is never applied twice. */
export async function apiAdjustMemberPoints(
    userId: string,
    body: PointsAdjustmentRequest,
    idempotencyKey: string,
): Promise<void> {
    await call(
        'post',
        '/api/v1/gyms/mine/members/{userId}/points/adjustments',
        {
            params: { userId },
            headers: { 'Idempotency-Key': idempotencyKey },
            body,
        },
    )
}
