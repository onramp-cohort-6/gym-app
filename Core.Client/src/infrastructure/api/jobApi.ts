import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import { downloadBlob } from '@/utils/downloadBlob'

export enum JobRunStatus {
    Scheduled = 1,
    Running = 2,
    Succeeded = 3,
    Failed = 4,
}

export enum JobLogLevel {
    Debug = 1,
    Information = 2,
    Warning = 3,
    Error = 4,
}

export interface JobRun {
    id: string
    status: JobRunStatus
    scheduledAt: string
    startedAt: string | null
    completedAt: string | null
    triggeredBy: string | null
    triggeredByName: string | null
    error: string | null
    progressPercent: number | null
    processedItems: number | null
    totalItems: number | null
    progressMessage: string | null
    durationMs: number | null
    logCount: number
}

export interface JobSummary {
    key: string
    name: string
    description: string
    cronExpression: string
    cronDescription: string
    timeZoneId: string
    isEnabled: boolean
    nextRunAt: string | null
    latestRun: JobRun | null
    totalRuns: number
    succeededRuns: number
    failedRuns: number
}

export interface JobDetail {
    key: string
    name: string
    description: string
    cronExpression: string
    cronDescription: string
    timeZoneId: string
    isEnabled: boolean
    logRetentionDays: number
    maxLogLinesPerRun: number
    nextOccurrences: string[]
    latestRun: JobRun | null
    totalRuns: number
    succeededRuns: number
    failedRuns: number
    averageDurationMs: number | null
    lastSucceededAt: string | null
    lastFailedAt: string | null
}

export interface UpdateJobScheduleRequest {
    cronExpression: string
    timeZoneId: string
    isEnabled: boolean
    logRetentionDays: number
    maxLogLinesPerRun: number
}

export interface DescribeCronRequest {
    cronExpression: string
    timeZoneId: string
}

export interface DescribeCronResponse {
    isValid: boolean
    description: string | null
    nextOccurrences: string[]
    error: string | null
}

export interface TriggerJobResponse {
    runId: string
}

export interface JobRunDetail extends JobRun {
    jobKey: string
    jobName: string
}

export interface JobRunLog {
    sequence: number
    timestamp: string
    elapsedMs: number
    level: JobLogLevel
    message: string
    source: string | null
    data: unknown
    exception: string | null
}

export interface JobRunLogsPage {
    items: JobRunLog[]
    lastSequence: number
    hasMore: boolean
    runStatus: JobRunStatus
}

export interface JobsQuery {
    from?: string
    to?: string
}

export interface JobRunsQuery extends JobsQuery {
    page: number
    pageSize: number
    status?: JobRunStatus
}

export interface JobRunLogsQuery {
    afterSequence?: number
    take?: number
    minLevel?: JobLogLevel
}

export interface PagedJobRuns {
    items: JobRun[]
    page: number
    pageSize: number
    totalCount: number
}

export interface JobRunStatusEvent {
    runId: string
    jobKey: string
    status: JobRunStatus
    startedAt: string | null
    completedAt: string | null
    error: string | null
}

export interface JobRunProgressEvent {
    runId: string
    progressPercent: number | null
    processedItems: number | null
    totalItems: number | null
    progressMessage: string | null
}

export interface JobRunLogsEvent {
    runId: string
    items: JobRunLog[]
}

function queryString(
    query: Record<string, string | number | boolean | undefined | null>,
): string {
    const params = new URLSearchParams()
    for (const [key, value] of Object.entries(query)) {
        if (value === undefined || value === null || value === '') continue
        params.set(key, String(value))
    }
    const value = params.toString()
    return value ? `?${value}` : ''
}

export function browserTimeZone(): string {
    return Intl.DateTimeFormat().resolvedOptions().timeZone
}

export async function apiGetJobs(query: JobsQuery = {}) {
    const raw = await apiClient.get<JobSummary[]>(
        `${endpointConfig.jobs}${queryString({
            from: query.from,
            to: query.to,
        })}`,
    )
    return handleResponse<ApiResponse<JobSummary[]>>(raw)
}

export async function apiGetJob(key: string, query: JobsQuery = {}) {
    const raw = await apiClient.get<JobDetail>(
        `${endpointConfig.jobByKey(key)}${queryString({
            from: query.from,
            to: query.to,
        })}`,
    )
    return handleResponse<ApiResponse<JobDetail>>(raw)
}

export async function apiUpdateJobSchedule(
    key: string,
    request: UpdateJobScheduleRequest,
) {
    const raw = await apiClient.put<JobDetail>(
        endpointConfig.jobSchedule(key),
        request,
    )
    return handleResponse<ApiResponse<JobDetail>>(raw)
}

export async function apiDescribeCron(request: DescribeCronRequest) {
    const raw = await apiClient.post<DescribeCronResponse>(
        endpointConfig.jobCronDescribe,
        request,
    )
    return handleResponse<ApiResponse<DescribeCronResponse>>(raw)
}

export async function apiGetJobRuns(jobKey: string, query: JobRunsQuery) {
    const raw = await apiClient.get<PagedJobRuns>(
        `${endpointConfig.jobRuns(jobKey)}${queryString({
            from: query.from,
            to: query.to,
            page: query.page,
            pageSize: query.pageSize,
            status: query.status,
        })}`,
    )
    return handleResponse<ApiResponse<PagedJobRuns>>(raw)
}

export async function apiTriggerJob(jobKey: string) {
    const raw = await apiClient.post<TriggerJobResponse>(
        endpointConfig.jobTrigger(jobKey),
    )
    return handleResponse<ApiResponse<TriggerJobResponse>>(raw)
}

export async function apiGetJobRun(runId: string) {
    const raw = await apiClient.get<JobRunDetail>(
        endpointConfig.jobRunById(runId),
    )
    return handleResponse<ApiResponse<JobRunDetail>>(raw)
}

export async function apiGetJobRunLogs(
    runId: string,
    query: JobRunLogsQuery = {},
) {
    const raw = await apiClient.get<JobRunLogsPage>(
        `${endpointConfig.jobRunLogs(runId)}${queryString({
            afterSequence: query.afterSequence,
            take: query.take,
            minLevel: query.minLevel,
        })}`,
    )
    return handleResponse<ApiResponse<JobRunLogsPage>>(raw)
}

export async function apiExportJobRunLogs(
    runId: string,
    minLevel?: JobLogLevel,
): Promise<void> {
    const { blob, filename } = await apiClient.getBlob(
        `${endpointConfig.jobRunLogsExport(runId)}${queryString({ minLevel })}`,
    )
    downloadBlob(blob, filename ?? `job-run-${runId}.log`)
}
