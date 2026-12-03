import type { JobDetail } from '@/infrastructure/api/jobApi'

export interface JobDetailHeaderSectionProps {
    job: JobDetail | null
    loading: boolean
    error: string
    forbidden: boolean
    notFound: boolean
    toggling: boolean
    triggering: boolean
    onBack: () => void
    onToggleEnabled: (checked: boolean) => void
    onTrigger: () => void
    onEditSchedule: () => void
}
