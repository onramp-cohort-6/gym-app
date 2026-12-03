import { useTranslation } from 'react-i18next'
import { Card } from '@/kit/ui'
import {
    PiCheckCircleDuotone,
    PiClockDuotone,
    PiListNumbersDuotone,
    PiPlayDuotone,
    PiWarningDuotone,
    PiXCircleDuotone,
} from 'react-icons/pi'
import {
    formatDurationMs,
    formatLocalDateTime,
    formatSuccessRate,
} from '@/features/jobs/hooks/jobPresentation'
import type { JobKpiSectionProps } from '@/features/jobs/JobDetail/sections/JobKpiSection/interfaces'
import LedgerStatCard from '@/components/ledger/LedgerStatCard'
import LedgerStatRow from '@/components/ledger/LedgerStatRow'
import useIsPhone from '@/hooks/useIsPhone'
import '@/features/jobs/JobDetail/sections/JobKpiSection/styles/index.css'

export default function JobKpiSection(props: JobKpiSectionProps) {
    const { t } = useTranslation()
    const { job } = props
    const isPhone = useIsPhone()
    const successRate = formatSuccessRate(job.succeededRuns, job.failedRuns)
    const averageDuration = formatDurationMs(job.averageDurationMs)
    const lastSuccess = formatLocalDateTime(job.lastSucceededAt)
    const lastFailure = formatLocalDateTime(job.lastFailedAt)

    if (isPhone) {
        return (
            <LedgerStatRow>
                <LedgerStatCard
                    label={t('jobs.kpi.total')}
                    value={job.totalRuns}
                    format="count"
                    tone="blue"
                    icon={<PiListNumbersDuotone />}
                />
                <LedgerStatCard
                    label={t('jobs.kpi.succeeded')}
                    value={job.succeededRuns}
                    format="count"
                    tone="emerald"
                    icon={<PiCheckCircleDuotone />}
                />
                <LedgerStatCard
                    label={t('jobs.kpi.failed')}
                    value={job.failedRuns}
                    format="count"
                    tone="rose"
                    icon={<PiXCircleDuotone />}
                />
                <LedgerStatCard
                    label={t('jobs.kpi.successRate')}
                    value={0}
                    valueText={successRate}
                    format="count"
                    tone="cyan"
                    icon={<PiPlayDuotone />}
                    isEmpty={false}
                />
                <LedgerStatCard
                    label={t('jobs.kpi.averageDuration')}
                    value={job.averageDurationMs}
                    valueText={averageDuration}
                    format="count"
                    tone="violet"
                    icon={<PiClockDuotone />}
                    isEmpty={job.averageDurationMs === null}
                />
                <LedgerStatCard
                    label={t('jobs.kpi.lastSuccess')}
                    value={0}
                    valueText={lastSuccess}
                    format="count"
                    tone="emerald"
                    icon={<PiCheckCircleDuotone />}
                    isEmpty={!job.lastSucceededAt}
                />
                <LedgerStatCard
                    label={t('jobs.kpi.lastFailure')}
                    value={0}
                    valueText={lastFailure}
                    format="count"
                    tone="amber"
                    icon={<PiWarningDuotone />}
                    isEmpty={!job.lastFailedAt}
                />
            </LedgerStatRow>
        )
    }

    const items = [
        { title: t('jobs.kpi.total'), value: job.totalRuns },
        { title: t('jobs.kpi.succeeded'), value: job.succeededRuns },
        { title: t('jobs.kpi.failed'), value: job.failedRuns },
        {
            title: t('jobs.kpi.successRate'),
            value: successRate,
        },
        {
            title: t('jobs.kpi.averageDuration'),
            value: averageDuration,
        },
        {
            title: t('jobs.kpi.lastSuccess'),
            value: lastSuccess,
        },
        {
            title: t('jobs.kpi.lastFailure'),
            value: lastFailure,
        },
    ]
    return (
        <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
            {items.map((item) => (
                <Card key={item.title}>
                    <div className="text-sm text-gray-500 mb-2">
                        {item.title}
                    </div>
                    <h4>{item.value}</h4>
                </Card>
            ))}
        </div>
    )
}
