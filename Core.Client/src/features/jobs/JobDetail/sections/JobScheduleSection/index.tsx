import { useTranslation } from 'react-i18next'
import { Alert, Button, Card, Input } from '@/kit/ui'
import CronBuilderDialog from '@/features/jobs/JobDetail/sections/CronBuilderDialog'
import useJobScheduleSection from '@/features/jobs/JobDetail/sections/JobScheduleSection/hooks'
import type { JobScheduleSectionProps } from '@/features/jobs/JobDetail/sections/JobScheduleSection/interfaces'
import useIsPhone from '@/hooks/useIsPhone'
import '@/features/jobs/JobDetail/sections/JobScheduleSection/styles/index.css'

export default function JobScheduleSection(props: JobScheduleSectionProps) {
    const { t } = useTranslation()
    const view = useJobScheduleSection(props)
    const isPhone = useIsPhone()
    return (
        <Card>
            <div className="flex flex-col gap-4">
                <div className="flex items-center justify-between gap-4">
                    <div>
                        <h4>{t('jobs.schedule.title')}</h4>
                        <p className="text-sm text-gray-500">
                            {t('jobs.schedule.description')}
                        </p>
                    </div>
                    {!isPhone && (
                        <Button onClick={props.onOpenBuilder}>
                            {t('jobs.schedule.edit')}
                        </Button>
                    )}
                </div>
                <div>
                    <p className="text-base font-semibold text-gray-900 dark:text-gray-100 md:text-sm md:font-normal md:text-gray-500">
                        {props.job.cronDescription}
                    </p>
                    <p className="mt-1 break-all font-mono text-xs text-gray-400">
                        {view.expression}
                    </p>
                    <p className="mt-1 text-xs text-gray-400">
                        {t('jobs.schedule.zone', {
                            zone: props.job.timeZoneId,
                        })}
                    </p>
                </div>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                    <label className="flex flex-col gap-1 text-sm">
                        {t('jobs.schedule.retention')}
                        <Input
                            type="number"
                            min={1}
                            max={365}
                            value={props.retentionDays}
                            onChange={(e) =>
                                props.onRetentionChange(Number(e.target.value))
                            }
                        />
                    </label>
                    <label className="flex flex-col gap-1 text-sm">
                        {t('jobs.schedule.maxLines')}
                        <Input
                            type="number"
                            min={1000}
                            max={200000}
                            value={props.maxLogLines}
                            onChange={(e) =>
                                props.onMaxLogLinesChange(
                                    Number(e.target.value),
                                )
                            }
                        />
                    </label>
                </div>
                {props.unsaved && (
                    <Alert type="info">{t('jobs.schedule.unsaved')}</Alert>
                )}
                {view.mappedError && (
                    <Alert showIcon type="danger">
                        {view.mappedError}
                    </Alert>
                )}
                <div>
                    <Button
                        variant="solid"
                        loading={props.saving}
                        disabled={props.saving}
                        onClick={props.onSave}
                    >
                        {t('jobs.schedule.save')}
                    </Button>
                </div>
            </div>
            <CronBuilderDialog
                isOpen={props.builderOpen}
                expression={view.expression}
                saving={props.saving}
                error={props.builderOpen ? view.mappedError : ''}
                onClose={props.onCloseBuilder}
                onUse={props.onUseExpression}
            />
        </Card>
    )
}
