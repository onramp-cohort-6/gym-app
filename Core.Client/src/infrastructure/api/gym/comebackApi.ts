import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/** M10 Comeback: the rules, the detected members, and approving or rejecting them. */

export type ComebackRuleDto = GymSchema<'ComebackRuleDto'>
export type SaveComebackRuleRequest = GymSchema<'SaveComebackRuleRequest'>
export type ComebackCaseDto = GymSchema<'ComebackCaseDto'>
export type ComebackCaseStatus = GymSchema<'ComebackCaseStatus'>
export type ComebackApprovalDto = GymSchema<'ComebackApprovalDto'>
export type ComebackRejectionDto = GymSchema<'ComebackRejectionDto'>

export type ComebackCasesQuery = GymQuery<'get', '/api/v1/comeback/cases'>

/** The most cases one approval takes. */
export const COMEBACK_APPROVE_LIMIT = 500

export async function apiGetComebackRules(): Promise<ComebackRuleDto[]> {
    return (await call('get', '/api/v1/comeback/rules')).items
}

export function apiCreateComebackRule(
    body: SaveComebackRuleRequest,
): Promise<ComebackRuleDto> {
    return call('post', '/api/v1/comeback/rules', { body })
}

export function apiUpdateComebackRule(
    id: string,
    body: SaveComebackRuleRequest,
): Promise<ComebackRuleDto> {
    return call('put', '/api/v1/comeback/rules/{id}', { params: { id }, body })
}

export function apiGetComebackCases(
    query: ComebackCasesQuery = {},
): Promise<PagedResult<ComebackCaseDto>> {
    return call('get', '/api/v1/comeback/cases', { query })
}

export function apiApproveComebackCases(
    caseIds: string[],
    message: string | null,
): Promise<ComebackApprovalDto> {
    return call('post', '/api/v1/comeback/cases/approve', {
        body: { caseIds, message },
    })
}

export function apiRejectComebackCases(
    caseIds: string[],
): Promise<ComebackRejectionDto> {
    return call('post', '/api/v1/comeback/cases/reject', {
        body: { caseIds },
    })
}

export type ComebackGroupResultDto = GymSchema<'ComebackGroupResultDto'>
export type ComebackResultsDto = GymSchema<'ComebackResultsDto'>

export type ComebackResultsQuery = GymQuery<'get', '/api/v1/comeback/results'>

export function apiGetComebackResults(
    query: ComebackResultsQuery = {},
): Promise<ComebackResultsDto> {
    return call('get', '/api/v1/comeback/results', { query })
}
