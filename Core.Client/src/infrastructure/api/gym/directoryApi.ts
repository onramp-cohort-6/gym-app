import { call } from './call'
import type { GymSchema } from './call'

/**
 * M1 gym discovery, the staff side: the listing of the session gym (gym admin only) and the fixed lists
 * behind it. No gym id is sent. The public directory itself is for the member app.
 */

export type GymListingDto = GymSchema<'GymListingDto'>
export type UpdateGymListingRequest = GymSchema<'UpdateGymListingRequest'>
export type GymOpeningHoursDto = GymSchema<'GymOpeningHoursDto'>
export type DayOfWeek = GymSchema<'DayOfWeek'>
export type DirectoryOptionDto = GymSchema<'DirectoryOptionDto'>
export type DirectoryOptionsDto = GymSchema<'DirectoryOptionsDto'>

export function apiGetGymListing(): Promise<GymListingDto> {
    return call('get', '/api/v1/gyms/mine/listing')
}

/** Replaces the whole listing: an empty field clears it. */
export function apiUpdateGymListing(
    body: UpdateGymListingRequest,
): Promise<GymListingDto> {
    return call('put', '/api/v1/gyms/mine/listing', { body })
}

/** The city and amenity codes a gym can pick, with both names. */
export function apiGetDirectoryOptions(): Promise<DirectoryOptionsDto> {
    return call('get', '/api/v1/directory/options')
}
