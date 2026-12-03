import { useTranslation } from 'react-i18next'
import { Progress } from '@/kit/ui'
import useJobRunProgressSection from '@/features/jobs/JobRunDetail/sections/JobRunProgressSection/hooks'
import type { JobRunProgressSectionProps } from '@/features/jobs/JobRunDetail/sections/JobRunProgressSection/interfaces'
import '@/features/jobs/JobRunDetail/sections/JobRunProgressSection/styles/index.css'

export default function JobRunProgressSection(
    props: JobRunProgressSectionProps,
) {
    const { t } = useTranslation()
    const view = useJobRunProgressSection(props)
    const counts =
        view.processed !== null && view.total !== null
            ? t('jobs.run.processed', {
                  processed: view.processed,
                  total: view.total,
              })
            : ''
    return (
        <section
            className={
                view.indeterminate ? 'job-progress-indeterminate' : undefined
            }
        >
            <Progress
                percent={view.indeterminate ? 35 : view.percent}
                customColorClass={view.colorClass}
                customInfo={counts || `${view.percent}%`}
            />
            {view.message && (
                <p className="mt-1 text-xs text-gray-500 md:mt-2 md:text-sm">
                    {view.message}
                </p>
            )}
        </section>
    )
}
