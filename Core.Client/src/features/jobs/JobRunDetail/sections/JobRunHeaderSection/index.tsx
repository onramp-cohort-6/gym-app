import { useTranslation } from 'react-i18next'
import { Alert, Button, Tag } from '@/kit/ui'
import {
    formatLocalDateTime,
    jobStatus,
} from '@/features/jobs/hooks/jobPresentation'
import type { JobRunHeaderSectionProps } from '@/features/jobs/JobRunDetail/sections/JobRunHeaderSection/interfaces'
import useIsPhone from '@/hooks/useIsPhone'
import { PiArrowLeftBold } from 'react-icons/pi'
import '@/features/jobs/JobRunDetail/sections/JobRunHeaderSection/styles/index.css'

export default function JobRunHeaderSection(props: JobRunHeaderSectionProps) {
    const { t } = useTranslation()
    const isPhone = useIsPhone()
    const status = jobStatus(props.run?.status)
    return (
        <section className="flex flex-col gap-4">
            {!props.embedded && !isPhone && (
                <button
                    type="button"
                    className="inline-flex w-fit items-center gap-1 text-start text-sm text-primary hover:underline"
                    onClick={props.onBack}
                >
                    <PiArrowLeftBold className="rtl:rotate-180" />
                    {t('jobs.run.back')}
                </button>
            )}
            {props.forbidden && (
                <Alert showIcon type="danger">
                    {t('jobs.detail.forbidden')}
                </Alert>
            )}
            {props.notFound && (
                <Alert showIcon type="warning">
                    {t('jobs.run.notFound')}
                </Alert>
            )}
            {props.loading && !props.run && (
                <p className="text-sm text-gray-500">
                    {t('jobs.list.refresh')}
                </p>
            )}
            {props.error && !props.forbidden && !props.notFound && (
                <Alert showIcon type="danger">
                    {props.error}
                </Alert>
            )}
            {props.run && (
                <div className="flex flex-col gap-2">
                    <div>
                        <div className="flex items-center gap-2">
                            {!props.embedded && isPhone && (
                                <button
                                    type="button"
                                    aria-label={t('jobs.run.back')}
                                    className="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-primary"
                                    onClick={props.onBack}
                                >
                                    <PiArrowLeftBold className="rtl:rotate-180" />
                                </button>
                            )}
                            <h3 className="mb-0 min-w-0 flex-1 truncate text-lg md:text-2xl">
                                {props.run.jobName}
                            </h3>
                            <Tag className={status.className}>
                                {status.label}
                            </Tag>
                        </div>
                        <p className="mt-1 hidden text-sm text-gray-500 md:block">
                            {t('jobs.run.subtitle')}
                        </p>
                    </div>
                    <div className="flex min-w-0 items-center gap-2 text-sm">
                        <span className="min-w-0 flex-1 truncate font-mono">
                            {props.run.id}
                        </span>
                        <Button size="xs" onClick={props.onCopyId}>
                            {t('jobs.run.copyId')}
                        </Button>
                    </div>
                    <dl className="grid grid-cols-2 gap-2 text-sm">
                        <div>
                            <dt className="text-gray-500">
                                {t('jobs.run.triggeredBy')}
                            </dt>
                            <dd>
                                {props.run.triggeredByName ??
                                    t('jobs.history.scheduleTrigger')}
                            </dd>
                        </div>
                        <div>
                            <dt className="text-gray-500">
                                {t('jobs.run.duration')}
                            </dt>
                            <dd>{props.durationLabel}</dd>
                        </div>
                        <div>
                            <dt className="text-gray-500">
                                {t('jobs.run.scheduled')}
                            </dt>
                            <dd>
                                {formatLocalDateTime(props.run.scheduledAt)}
                            </dd>
                        </div>
                        <div>
                            <dt className="text-gray-500">
                                {t('jobs.run.started')}
                            </dt>
                            <dd>{formatLocalDateTime(props.run.startedAt)}</dd>
                        </div>
                        <div>
                            <dt className="text-gray-500">
                                {t('jobs.run.completed')}
                            </dt>
                            <dd>
                                {formatLocalDateTime(props.run.completedAt)}
                            </dd>
                        </div>
                    </dl>
                </div>
            )}
        </section>
    )
}
