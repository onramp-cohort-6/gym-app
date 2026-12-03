import { useTranslation } from 'react-i18next'
import { Alert, DatePicker, Drawer, Select, Tag } from '@/kit/ui'
import DataTable from '@/kit/shared/DataTable'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import dayjs from 'dayjs'
import { JobRunStatus } from '@/infrastructure/api/jobApi'
import { JobRunDetailView } from '@/features/jobs/JobRunDetail'
import useJobRunHistorySection from '@/features/jobs/JobDetail/sections/JobRunHistorySection/hooks'
import type { JobRunHistorySectionProps } from '@/features/jobs/JobDetail/sections/JobRunHistorySection/interfaces'
import LedgerMobileList from '@/components/ledger/LedgerMobileList'
import LedgerMobileRow from '@/components/ledger/LedgerMobileRow'
import LedgerSheet from '@/components/ledger/LedgerSheet'
import useIsPhone from '@/hooks/useIsPhone'
import {
    formatRelative,
    jobDuration,
    jobStatus,
} from '@/features/jobs/hooks/jobPresentation'
import '@/features/jobs/JobDetail/sections/JobRunHistorySection/styles/index.css'

interface StatusOption {
    value: string
    label: string
}

export default function JobRunHistorySection(props: JobRunHistorySectionProps) {
    const { t } = useTranslation()
    const state = useJobRunHistorySection(props)
    const isPhone = useIsPhone()
    const statusOptions: StatusOption[] = [
        { value: '', label: t('jobs.history.allStatuses') },
        {
            value: String(JobRunStatus.Scheduled),
            label: t('jobs.status.scheduled'),
        },
        {
            value: String(JobRunStatus.Running),
            label: t('jobs.status.running'),
        },
        {
            value: String(JobRunStatus.Succeeded),
            label: t('jobs.status.succeeded'),
        },
        { value: String(JobRunStatus.Failed), label: t('jobs.status.failed') },
    ]
    const selectedStatus =
        statusOptions.find(
            (option) =>
                option.value ===
                (state.status === undefined ? '' : String(state.status)),
        ) ?? statusOptions[0]

    return (
        <section>
            <AdaptiveCard bodyClass="flex flex-col gap-4">
                <div>
                    <h4>{t('jobs.history.title')}</h4>
                    <p className="text-sm text-gray-500">
                        {t('jobs.history.description')}
                    </p>
                </div>
                <div className="flex flex-wrap gap-4">
                    <label className="flex w-full min-w-0 flex-col gap-1 text-sm sm:min-w-40 sm:w-auto">
                        {t('jobs.history.status')}
                        <Select<StatusOption>
                            options={statusOptions}
                            value={selectedStatus}
                            onChange={(option) =>
                                state.setStatus(
                                    option?.value
                                        ? (Number(option.value) as JobRunStatus)
                                        : undefined,
                                )
                            }
                        />
                    </label>
                    <label className="flex flex-col gap-1 text-sm">
                        {t('jobs.history.from')}
                        <DatePicker
                            value={
                                state.range.dateFrom
                                    ? dayjs(state.range.dateFrom).toDate()
                                    : null
                            }
                            onChange={(date) =>
                                state.setRange({
                                    ...state.range,
                                    dateFrom: date
                                        ? dayjs(date)
                                              .startOf('day')
                                              .toISOString()
                                        : '',
                                })
                            }
                        />
                    </label>
                    <label className="flex flex-col gap-1 text-sm">
                        {t('jobs.history.to')}
                        <DatePicker
                            value={
                                state.range.dateTo
                                    ? dayjs(state.range.dateTo).toDate()
                                    : null
                            }
                            onChange={(date) =>
                                state.setRange({
                                    ...state.range,
                                    dateTo: date
                                        ? dayjs(date).endOf('day').toISOString()
                                        : '',
                                })
                            }
                        />
                    </label>
                </div>
                {state.error && (
                    <Alert showIcon type="danger">
                        {state.error}
                    </Alert>
                )}
                {isPhone ? (
                    <LedgerMobileList
                        items={state.runs.items}
                        getKey={(run) => run.id}
                        loading={state.loading}
                        emptyText={t('jobs.history.empty')}
                        hasMore={
                            state.runs.items.length < state.runs.totalCount
                        }
                        renderRow={(run) => {
                            const status = jobStatus(run.status)
                            return (
                                <LedgerMobileRow
                                    primary={
                                        <Tag className={status.className}>
                                            {status.label}
                                        </Tag>
                                    }
                                    secondary={`${t('jobs.history.started')}: ${formatRelative(run.startedAt ?? run.scheduledAt)}`}
                                    trailing={jobDuration(run)}
                                    trailingCaption={t('jobs.history.duration')}
                                    onClick={() => state.openRun(run.id)}
                                />
                            )
                        }}
                        onLoadMore={() => state.setPage(state.page + 1)}
                    />
                ) : (
                    <div>
                        <DataTable
                            instanceId="job-run-history"
                            columns={state.columns}
                            data={state.runs.items}
                            loading={state.loading}
                            noData={!state.runs.items.length}
                            pageSizes={[10, 20, 50, 100, 200]}
                            pagingData={{
                                pageIndex: state.page,
                                pageSize: state.pageSize,
                                total: state.runs.totalCount,
                            }}
                            onPaginationChange={state.setPage}
                            onSelectChange={state.setPageSize}
                        />
                    </div>
                )}
            </AdaptiveCard>
            {isPhone ? (
                <LedgerSheet
                    isOpen={state.selectedRunId !== null}
                    title={t('jobs.history.title')}
                    onClose={state.closeRun}
                >
                    {state.selectedRunId && (
                        <JobRunDetailView
                            embedded
                            runId={state.selectedRunId}
                        />
                    )}
                </LedgerSheet>
            ) : (
                <Drawer
                    isOpen={state.selectedRunId !== null}
                    width={960}
                    title={t('jobs.history.title')}
                    onClose={state.closeRun}
                    onRequestClose={state.closeRun}
                >
                    {state.selectedRunId && (
                        <JobRunDetailView
                            embedded
                            runId={state.selectedRunId}
                        />
                    )}
                </Drawer>
            )}
        </section>
    )
}
