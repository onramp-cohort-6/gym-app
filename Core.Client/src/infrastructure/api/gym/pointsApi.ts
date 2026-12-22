import { call } from './call'
import type { GymSchema } from './call'

/**
 * M4 Points, staff side: point rules, and double-points windows. Every route is a contract
 * stub for now (sample data in development, `NotImplementedError` otherwise).
 */

export type PointRuleDto = GymSchema<'PointRuleDto'>
export type UpdatePointRuleRequest = GymSchema<'UpdatePointRuleRequest'>
export type DoublePointsWindowDto = GymSchema<'DoublePointsWindowDto'>
export type SaveDoublePointsWindowRequest =
    GymSchema<'SaveDoublePointsWindowRequest'>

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
