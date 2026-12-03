import type { JobRunDetail } from '@/infrastructure/api/jobApi'

export interface JobRunHeaderSectionProps {
    run: JobRunDetail | null
    loading: boolean
    error: string
    forbidden: boolean
    notFound: boolean
    durationLabel: string
    embedded: boolean
    onBack: () => void
    onCopyId: () => void
}
