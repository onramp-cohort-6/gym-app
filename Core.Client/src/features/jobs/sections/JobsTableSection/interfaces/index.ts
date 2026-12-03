import type { JobSummary } from '@/infrastructure/api/jobApi'

export interface JobsTableSectionProps {
    jobs: JobSummary[]
    loading: boolean
    disabled: boolean
    triggerTarget: JobSummary | null
    triggering: boolean
    onOpen: (job: JobSummary) => void
    onEdit: (job: JobSummary) => void
    onTrigger: (job: JobSummary) => void
    onCancelTrigger: () => void
    onConfirmTrigger: () => void
}
