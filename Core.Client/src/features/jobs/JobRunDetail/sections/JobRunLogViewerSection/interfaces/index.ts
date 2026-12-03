import type { JobRunLog, JobRunStatus } from '@/infrastructure/api/jobApi'

export interface JobRunLogViewerSectionProps {
    runId: string
    status: JobRunStatus
    logs: JobRunLog[]
    live: boolean
}

export interface LogLevelOption {
    value: string
    label: string
}

export interface HighlightPart {
    text: string
    match: boolean
}
