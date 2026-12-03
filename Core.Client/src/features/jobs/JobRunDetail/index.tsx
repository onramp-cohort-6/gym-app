import type { JobRunDetailProps } from '@/features/jobs/JobRunDetail/interfaces'
import useJobRunDetailPage from '@/features/jobs/JobRunDetail/hooks'
import JobRunHeaderSection from '@/features/jobs/JobRunDetail/sections/JobRunHeaderSection'
import JobRunProgressSection from '@/features/jobs/JobRunDetail/sections/JobRunProgressSection'
import JobRunErrorSection from '@/features/jobs/JobRunDetail/sections/JobRunErrorSection'
import JobRunLogViewerSection from '@/features/jobs/JobRunDetail/sections/JobRunLogViewerSection'
import '@/features/jobs/JobRunDetail/styles/index.css'

export function JobRunDetailView(props: JobRunDetailProps) {
    const state = useJobRunDetailPage(props)
    return (
        <div
            className={
                state.embedded
                    ? 'flex flex-col gap-4'
                    : 'flex flex-col gap-6 p-4 md:p-6'
            }
        >
            <JobRunHeaderSection
                run={state.run}
                loading={state.loading}
                error={state.error}
                forbidden={state.forbidden}
                notFound={state.notFound}
                durationLabel={state.durationLabel}
                embedded={state.embedded}
                onBack={state.goBack}
                onCopyId={state.copyId}
            />
            {state.run && (
                <>
                    <JobRunProgressSection run={state.run} />
                    <JobRunErrorSection error={state.run.error} />
                    <JobRunLogViewerSection
                        runId={state.run.id}
                        status={state.run.status}
                        logs={state.logs}
                        live={state.live}
                    />
                </>
            )}
        </div>
    )
}

export default function JobRunDetail() {
    return <JobRunDetailView />
}
