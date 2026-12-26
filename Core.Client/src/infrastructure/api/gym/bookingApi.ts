import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/**
 * M3 Booking: the staff side of the session gym's booking requests. `localDate` and `localStartTime` are
 * gym-local; convert them with `./dates`.
 */

export type BookingStatus = GymSchema<'BookingStatus'>
export type StaffBookingDto = GymSchema<'StaffBookingDto'>
export type BookingDecisionDto = GymSchema<'BookingDecisionDto'>
export type SetBookingStatusRequest = GymSchema<'SetBookingStatusRequest'>
export type BookingsQuery = GymQuery<'get', '/api/v1/bookings'>

/** One entry of the service filter. */
export interface BookingServiceOption {
    id: string
    name: string
}

export function apiGetBookings(
    query: BookingsQuery = {},
): Promise<PagedResult<StaffBookingDto>> {
    return call('get', '/api/v1/bookings', { query })
}

export function apiSetBookingStatus(
    id: string,
    body: SetBookingStatusRequest,
): Promise<BookingDecisionDto> {
    return call('put', '/api/v1/bookings/{id}/status', {
        params: { id },
        body,
    })
}

/** Safety stop so a misbehaving server can never keep the filter loading forever. */
const MAX_SERVICE_PAGES = 20

/** Every service of the gym, for the service filter (the route is cursor-paged). */
export async function apiGetBookingServices(): Promise<BookingServiceOption[]> {
    const options: BookingServiceOption[] = []
    let cursor: string | undefined
    for (let page = 0; page < MAX_SERVICE_PAGES; page++) {
        const result = await call('get', '/api/v1/services', {
            query: { cursor, take: 50 },
        })
        options.push(...result.items.map(({ id, name }) => ({ id, name })))
        if (!result.nextCursor) break
        cursor = result.nextCursor
    }
    return options
}
