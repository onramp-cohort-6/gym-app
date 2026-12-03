import { JobRunStatus } from '@/infrastructure/api/jobApi'
import type { JobRunProgressSectionProps } from '@/features/jobs/JobRunDetail/sections/JobRunProgressSection/interfaces'

export default function useJobRunProgressSection(
    props: JobRunProgressSectionProps,
) {
    const { run } = props
    const indeterminate =
        run.status === JobRunStatus.Scheduled ||
        (run.status === JobRunStatus.Running &&
            (run.progressPercent === null || run.progressPercent === 0) &&
            !run.processedItems)
    let colorClass = 'bg-primary'
    if (run.status === JobRunStatus.Succeeded) colorClass = 'bg-emerald-500'
    if (run.status === JobRunStatus.Failed) colorClass = 'bg-red-500'
    return {
        indeterminate,
        percent: run.progressPercent ?? 0,
        colorClass,
        message: run.progressMessage ?? '',
        processed: run.processedItems,
        total: run.totalItems,
    }
}
