import { useTranslation } from 'react-i18next'
import { Alert } from '@/kit/ui'
import type { JobRunErrorSectionProps } from '@/features/jobs/JobRunDetail/sections/JobRunErrorSection/interfaces'
import '@/features/jobs/JobRunDetail/sections/JobRunErrorSection/styles/index.css'

export default function JobRunErrorSection(props: JobRunErrorSectionProps) {
    const { t } = useTranslation()
    if (!props.error) return null
    return (
        <Alert showIcon type="danger" title={t('jobs.run.errorTitle')}>
            <pre className="mt-2 max-w-full min-w-0 overflow-x-hidden whitespace-pre-wrap break-words text-sm [overflow-wrap:anywhere]">
                {props.error}
            </pre>
        </Alert>
    )
}
