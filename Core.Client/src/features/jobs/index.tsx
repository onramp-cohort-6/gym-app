import Container from '@/kit/shared/Container'
import useJobsPage from '@/features/jobs/hooks'
import JobsHeaderSection from '@/features/jobs/sections/JobsHeaderSection'
import JobsKpiSection from '@/features/jobs/sections/JobsKpiSection'
import JobsTableSection from '@/features/jobs/sections/JobsTableSection'
import '@/features/jobs/styles/index.css'

export default function Jobs() {
    const state = useJobsPage()
    return (
        <Container className="flex flex-col gap-6">
            <JobsHeaderSection
                period={state.period}
                lastNMonths={state.lastNMonths}
                range={state.range}
                error={state.error}
                loading={state.loading}
                onPeriodChange={state.changePeriod}
                onRangeChange={state.changeRange}
                onRefresh={state.refresh}
            />
            <JobsKpiSection kpis={state.kpis} />
            <JobsTableSection
                jobs={state.jobs}
                loading={state.loading}
                disabled={state.forbidden}
                triggerTarget={state.triggerTarget}
                triggering={state.triggering}
                onOpen={state.openJob}
                onEdit={state.editJob}
                onTrigger={state.openTrigger}
                onCancelTrigger={state.closeTrigger}
                onConfirmTrigger={state.confirmTrigger}
            />
        </Container>
    )
}
