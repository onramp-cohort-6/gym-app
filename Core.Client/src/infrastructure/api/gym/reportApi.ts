import type { PagedResult } from '../utils/paging'
import { call } from './call'
import type { GymQuery, GymSchema } from './call'

/** M9 Reports and moderation, staff side: report cases and the actions taken on them. */

export type ReportCaseStatus = GymSchema<'ReportCaseStatus'>
export type ReportCaseRowDto = GymSchema<'ReportCaseRowDto'>
export type ReportCaseDto = GymSchema<'ReportCaseDto'>
export type ModerationActionType = GymSchema<'ModerationActionType'>
export type ReportCaseActionRequest = GymSchema<'ReportCaseActionRequest'>
export type ReportCaseActionResultDto = GymSchema<'ReportCaseActionResultDto'>

export type ReportCasesQuery = GymQuery<'get', '/api/v1/report-cases'>

export function apiGetReportCases(
    query: ReportCasesQuery = {},
): Promise<PagedResult<ReportCaseRowDto>> {
    return call('get', '/api/v1/report-cases', { query })
}

export function apiGetReportCase(id: string): Promise<ReportCaseDto> {
    return call('get', '/api/v1/report-cases/{id}', { params: { id } })
}

export function apiActOnReportCase(
    id: string,
    body: ReportCaseActionRequest,
): Promise<ReportCaseActionResultDto> {
    return call('post', '/api/v1/report-cases/{id}/actions', {
        params: { id },
        body,
    })
}
