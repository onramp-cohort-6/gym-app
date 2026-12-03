import useJobDetailPage from '@/features/jobs/JobDetail/hooks'
import JobDetailHeaderSection from '@/features/jobs/JobDetail/sections/JobDetailHeaderSection'
import JobScheduleSection from '@/features/jobs/JobDetail/sections/JobScheduleSection'
import JobKpiSection from '@/features/jobs/JobDetail/sections/JobKpiSection'
import JobRunHistorySection from '@/features/jobs/JobDetail/sections/JobRunHistorySection'
import '@/features/jobs/JobDetail/styles/index.css'

export default function JobDetailPage() {
    const state = useJobDetailPage()
    return (
        <div className="flex flex-col gap-6 p-4 pb-24 md:p-6 md:pb-6">
            <JobDetailHeaderSection
                job={state.job}
                loading={state.loading}
                error={state.error}
                forbidden={state.forbidden}
                notFound={state.notFound}
                toggling={state.toggling}
                triggering={state.triggering}
                onBack={state.goBack}
                onToggleEnabled={state.toggleEnabled}
                onTrigger={state.trigger}
                onEditSchedule={state.openBuilder}
            />
            {state.job && !state.forbidden && !state.notFound && (
                <>
                    <JobScheduleSection
                        job={state.job}
                        pendingCron={state.pendingCron}
                        retentionDays={state.retentionDays}
                        maxLogLines={state.maxLogLines}
                        saving={state.saving}
                        unsaved={state.unsaved}
                        scheduleError={state.scheduleError}
                        builderOpen={state.builderOpen}
                        onRetentionChange={state.setRetentionDays}
                        onMaxLogLinesChange={state.setMaxLogLines}
                        onOpenBuilder={state.openBuilder}
                        onCloseBuilder={() => state.setBuilderOpen(false)}
                        onUseExpression={state.useExpression}
                        onSave={state.savePending}
                    />
                    <JobKpiSection job={state.job} />
                    <JobRunHistorySection jobKey={state.job.key} />
                </>
            )}
        </div>
    )
}
