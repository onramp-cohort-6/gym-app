import type { JobDetail } from '@/infrastructure/api/jobApi'

export interface JobScheduleSectionProps {
    job: JobDetail
    pendingCron: string | null
    retentionDays: number
    maxLogLines: number
    saving: boolean
    unsaved: boolean
    scheduleError: string
    builderOpen: boolean
    onRetentionChange: (value: number) => void
    onMaxLogLinesChange: (value: number) => void
    onOpenBuilder: () => void
    onCloseBuilder: () => void
    onUseExpression: (expression: string) => void
    onSave: () => void
}
