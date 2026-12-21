import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/** M11 AI, staff side: questions the gym assistant handed over to staff, and staff answers. */

export type EscalationStatus = GymSchema<'EscalationStatus'>
export type EscalationRowDto = GymSchema<'EscalationRowDto'>
export type EscalationDto = GymSchema<'EscalationDto'>
export type EscalationAnsweredDto = GymSchema<'EscalationAnsweredDto'>
export type CloseEscalationRequest = GymSchema<'CloseEscalationRequest'>
export type EscalationClosedDto = GymSchema<'EscalationClosedDto'>

export type EscalationsQuery = GymQuery<'get', '/api/v1/assistant/escalations'>

export function apiGetEscalations(
    query: EscalationsQuery = {},
): Promise<PagedResult<EscalationRowDto>> {
    return call('get', '/api/v1/assistant/escalations', { query })
}

export function apiGetEscalation(id: string): Promise<EscalationDto> {
    return call('get', '/api/v1/assistant/escalations/{id}', {
        params: { id },
    })
}

export function apiAnswerEscalation(
    id: string,
    content: string,
): Promise<EscalationAnsweredDto> {
    return call('post', '/api/v1/assistant/escalations/{id}/answer', {
        params: { id },
        body: { content },
    })
}

export function apiCloseEscalation(
    id: string,
    body: CloseEscalationRequest,
): Promise<EscalationClosedDto> {
    return call('post', '/api/v1/assistant/escalations/{id}/close', {
        params: { id },
        body,
    })
}
