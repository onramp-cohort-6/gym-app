import { call } from './call'
import type { GymSchema } from './call'

/**
 * M4 Check-in, the staff side of the session gym: the printed check-in QR and the join code. Reading both and
 * rotating the QR are contract stubs for now (sample data in development, `NotImplementedError` otherwise).
 * Making a new join code is real and needs a gym admin.
 */

export type CheckInQrDto = GymSchema<'CheckInQrDto'>
export type JoinCodeDto = GymSchema<'JoinCodeDto'>

export function apiGetCheckInQr(): Promise<CheckInQrDto> {
    return call('get', '/api/v1/gyms/mine/check-in-qr')
}

export function apiRotateCheckInQr(): Promise<CheckInQrDto> {
    return call('post', '/api/v1/gyms/mine/check-in-qr/rotate')
}

export function apiGetJoinCode(): Promise<JoinCodeDto> {
    return call('get', '/api/v1/gyms/mine/join-code')
}

export function apiRegenerateJoinCode(): Promise<JoinCodeDto> {
    return call('post', '/api/v1/Gyms/mine/join-code/regenerate')
}
