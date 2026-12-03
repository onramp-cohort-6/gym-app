import { useTranslation } from 'react-i18next'
import { Card } from '@/kit/ui'
import {
    PiGearDuotone,
    PiPlayDuotone,
    PiWarningDuotone,
    PiCheckCircleDuotone,
} from 'react-icons/pi'
import type {
    JobsKpiSectionProps,
    JobsWidgetProps,
} from '@/features/jobs/sections/JobsKpiSection/interfaces'
import LedgerStatCard from '@/components/ledger/LedgerStatCard'
import LedgerStatRow from '@/components/ledger/LedgerStatRow'
import useIsPhone from '@/hooks/useIsPhone'
import '@/features/jobs/sections/JobsKpiSection/styles/index.css'

function Widget(props: JobsWidgetProps) {
    const { title, value, caption, icon, iconClass } = props
    return (
        <Card className="flex-1">
            <div className="flex justify-between gap-2 relative">
                <div>
                    <div className="mb-10 text-base">{title}</div>
                    <h3 className="mb-1">{value}</h3>
                    <span>{caption}</span>
                </div>
                <div
                    className={`flex items-center justify-center min-h-12 min-w-12 max-h-12 max-w-12 text-gray-900 rounded-full text-2xl ${iconClass}`}
                >
                    {icon}
                </div>
            </div>
        </Card>
    )
}

export default function JobsKpiSection(props: JobsKpiSectionProps) {
    const { t } = useTranslation()
    const { kpis } = props
    const isPhone = useIsPhone()

    if (isPhone) {
        return (
            <LedgerStatRow>
                <LedgerStatCard
                    label={t('jobs.list.kpiActive')}
                    value={kpis.activeJobs}
                    format="count"
                    tone="blue"
                    icon={<PiGearDuotone />}
                    tooltip={t('jobs.list.kpiActiveCaption')}
                />
                <LedgerStatCard
                    label={t('jobs.list.kpiRunning')}
                    value={kpis.runningNow}
                    format="count"
                    tone="amber"
                    icon={<PiPlayDuotone />}
                    tooltip={t('jobs.list.kpiRunningCaption')}
                />
                <LedgerStatCard
                    label={t('jobs.list.kpiFailed')}
                    value={kpis.failedJobs}
                    format="count"
                    tone="rose"
                    icon={<PiWarningDuotone />}
                    tooltip={t('jobs.list.kpiFailedCaption')}
                />
                <LedgerStatCard
                    label={t('jobs.list.kpiSuccess')}
                    value={kpis.successRate}
                    format="percent"
                    tone="emerald"
                    icon={<PiCheckCircleDuotone />}
                    tooltip={t('jobs.list.kpiSuccessCaption')}
                />
            </LedgerStatRow>
        )
    }

    return (
        <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
            <Widget
                title={t('jobs.list.kpiActive')}
                value={kpis.activeJobs}
                caption={t('jobs.list.kpiActiveCaption')}
                icon={<PiGearDuotone />}
                iconClass="bg-blue-200"
            />
            <Widget
                title={t('jobs.list.kpiRunning')}
                value={kpis.runningNow}
                caption={t('jobs.list.kpiRunningCaption')}
                icon={<PiPlayDuotone />}
                iconClass="bg-amber-200"
            />
            <Widget
                title={t('jobs.list.kpiFailed')}
                value={kpis.failedJobs}
                caption={t('jobs.list.kpiFailedCaption')}
                icon={<PiWarningDuotone />}
                iconClass="bg-red-200"
            />
            <Widget
                title={t('jobs.list.kpiSuccess')}
                value={
                    kpis.successRate === null
                        ? '—'
                        : `${kpis.successRate.toFixed(1)}%`
                }
                caption={t('jobs.list.kpiSuccessCaption')}
                icon={<PiCheckCircleDuotone />}
                iconClass="bg-emerald-200"
            />
        </div>
    )
}
