import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M3 staff timetable. `localDate` is a gym-local `ddMMyyyy` string and `localStartTime`/`startTime` a gym-local
 * `HH:mm`; convert with `./dates` and never through the viewer's time zone.
 */

export type StaffSessionDto = GymSchema<'StaffSessionDto'>
export type CreateSessionRequest = GymSchema<'CreateSessionRequest'>
export type UpdateSessionRequest = GymSchema<'UpdateSessionRequest'>
export type CancelSessionRequest = GymSchema<'CancelSessionRequest'>
export type SpaceDto = GymSchema<'SpaceDto'>
export type SaveSpaceRequest = GymSchema<'SaveSpaceRequest'>
export type SpaceHoursDto = GymSchema<'SpaceHoursDto'>
export type DayOfWeek = GymSchema<'DayOfWeek'>
export type MemberRef = GymSchema<'MemberRef'>
export type SessionsQuery = GymQuery<'get', '/api/v1/sessions'>

/** At most 31 days between `from` and `to`; not paged. */
export async function apiGetSessions(
    query: SessionsQuery,
): Promise<StaffSessionDto[]> {
    const result = await call('get', '/api/v1/sessions', { query })
    return result.items
}

/** One session, or a weekly series when `repeatUntil` is set. */
export function apiCreateSessions(body: CreateSessionRequest) {
    return call('post', '/api/v1/sessions', { body })
}

export function apiMoveSession(id: string, body: UpdateSessionRequest) {
    return call('put', '/api/v1/sessions/{id}', { params: { id }, body })
}

export function apiCancelSession(id: string, body: CancelSessionRequest) {
    return call('post', '/api/v1/sessions/{id}/cancel', {
        params: { id },
        body,
    })
}

/** Cancels every future session of the series. */
export function apiCancelSessionSeries(id: string, body: CancelSessionRequest) {
    return call('post', '/api/v1/session-series/{id}/cancel', {
        params: { id },
        body,
    })
}

export async function apiGetSpaces(): Promise<SpaceDto[]> {
    const result = await call('get', '/api/v1/spaces')
    return result.items
}

export function apiCreateSpace(body: SaveSpaceRequest) {
    return call('post', '/api/v1/spaces', { body })
}

/** `hours` replaces the whole set. */
export function apiUpdateSpace(id: string, body: SaveSpaceRequest) {
    return call('put', '/api/v1/spaces/{id}', { params: { id }, body })
}

export async function apiGetCoaches(): Promise<MemberRef[]> {
    const result = await call('get', '/api/v1/coaches')
    return result.items
}
