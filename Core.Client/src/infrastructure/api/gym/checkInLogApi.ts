import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M4 Check-in, staff side: the gym's check-in log and the logged correction (`checkin.manage`). The member-app
 * routes (`/check-ins/status`, `POST /check-ins`, `/me/check-ins`) are not here.
 */

export type StaffCheckInDto = GymSchema<'StaffCheckInDto'>
export type CheckInStatus = GymSchema<'CheckInStatus'>
export type CheckInMethod = GymSchema<'CheckInMethod'>
export type CheckInRefusalReason = GymSchema<'CheckInRefusalReason'>
export type CheckInCorrectionDto = GymSchema<'CheckInCorrectionDto'>
export type CheckInCorrectionRequest = GymSchema<'CheckInCorrectionRequest'>

export type CheckInLogQuery = GymQuery<'get', '/api/v1/check-ins'>

/** One page of check-ins in a date range (`from` and `to` are gym-local `ddMMyyyy`, both required). */
export function apiGetCheckInLog(
    query: CheckInLogQuery,
): Promise<PagedResult<StaffCheckInDto>> {
    return call('get', '/api/v1/check-ins', { query })
}

/** Logs a check-in by hand for a member and a day. Needs a reason; the row's method is `StaffCorrection`. */
export function apiCorrectCheckIn(
    body: CheckInCorrectionRequest,
): Promise<CheckInCorrectionDto> {
    return call('post', '/api/v1/check-ins/corrections', { body })
}
