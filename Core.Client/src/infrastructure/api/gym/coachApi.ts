import { call } from './call'
import type { GymSchema } from './call'

/** M3 Services and booking, staff side: coaches, their weekly hours and time off. */

export type CoachDto = GymSchema<'MemberRef'>
export type DayOfWeek = GymSchema<'DayOfWeek'>
export type AvailabilitySlotDto = GymSchema<'AvailabilitySlotDto'>
export type CoachAvailabilityDto = GymSchema<'CoachAvailabilityDto'>
export type TimeOffDto = GymSchema<'TimeOffDto'>
export type CreateTimeOffRequest = GymSchema<'CreateTimeOffRequest'>

export async function apiGetCoaches(): Promise<CoachDto[]> {
    return (await call('get', '/api/v1/coaches')).items
}

export function apiGetCoachAvailability(
    userId: string,
): Promise<CoachAvailabilityDto> {
    return call('get', '/api/v1/coaches/{userId}/availability', {
        params: { userId },
    })
}

/** Replaces the whole weekly set. */
export async function apiSetCoachAvailability(
    userId: string,
    weekly: AvailabilitySlotDto[],
): Promise<AvailabilitySlotDto[]> {
    const saved = await call('put', '/api/v1/coaches/{userId}/availability', {
        params: { userId },
        body: { weekly },
    })
    return saved.weekly
}

export function apiAddCoachTimeOff(
    userId: string,
    body: CreateTimeOffRequest,
): Promise<TimeOffDto> {
    return call('post', '/api/v1/coaches/{userId}/time-off', {
        params: { userId },
        body,
    })
}

export function apiRemoveCoachTimeOff(
    userId: string,
    id: string,
): Promise<void> {
    return call('delete', '/api/v1/coaches/{userId}/time-off/{id}', {
        params: { userId, id },
    })
}
