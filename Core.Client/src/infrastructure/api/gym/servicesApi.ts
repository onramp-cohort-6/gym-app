import type { CursorPage, CursorParams } from '../utils/paging'
import { call } from './call'
import type { GymSchema } from './call'

/** M3 Services of the session gym. A service is switched off with `isActive`, never deleted. */

export type ServiceKind = GymSchema<'ServiceKind'>
export type ServiceListItemDto = GymSchema<'ServiceListItemDto'>
export type ServiceDto = GymSchema<'ServiceDto'>
export type SaveServiceRequest = GymSchema<'SaveServiceRequest'>

export function apiGetServices(
    query: CursorParams & { kind?: ServiceKind } = {},
): Promise<CursorPage<ServiceListItemDto>> {
    return call('get', '/api/v1/services', { query })
}

/** The list rows have no capacity or `requiresCoach`; read one service before editing it. */
export function apiGetService(id: string): Promise<ServiceDto> {
    return call('get', '/api/v1/services/{id}', { params: { id } })
}

export function apiCreateService(
    body: SaveServiceRequest,
): Promise<ServiceDto> {
    return call('post', '/api/v1/services', { body })
}

export function apiUpdateService(
    id: string,
    body: SaveServiceRequest,
): Promise<ServiceDto> {
    return call('put', '/api/v1/services/{id}', { params: { id }, body })
}
