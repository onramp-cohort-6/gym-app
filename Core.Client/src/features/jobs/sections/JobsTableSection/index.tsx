import { useTranslation } from 'react-i18next'
import DataTable from '@/kit/shared/DataTable'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import useJobsTableSection from '@/features/jobs/sections/JobsTableSection/hooks'
import type { JobsTableSectionProps } from '@/features/jobs/sections/JobsTableSection/interfaces'
import LedgerMobileList from '@/components/ledger/LedgerMobileList'
import LedgerMobileRow from '@/components/ledger/LedgerMobileRow'
import useIsPhone from '@/hooks/useIsPhone'
import { Tag } from '@/kit/ui'
import {
    formatRelative,
    jobStatus,
} from '@/features/jobs/hooks/jobPresentation'
import '@/features/jobs/sections/JobsTableSection/styles/index.css'

export default function JobsTableSection(props: JobsTableSectionProps) {
    const { t } = useTranslation()
    const table = useJobsTableSection(props)
    const isPhone = useIsPhone()
    return (
        <>
            <AdaptiveCard>
                {isPhone ? (
                    <LedgerMobileList
                        items={table.paginatedJobs}
                        getKey={(job) => job.key}
                        loading={props.loading}
                        emptyText={t('jobs.list.empty')}
                        hasMore={
                            table.paginatedJobs.length < table.pagination.total
                        }
                        renderRow={(job) => {
                            const status = jobStatus(job.latestRun?.status)
                            return (
                                <LedgerMobileRow
                                    primary={
                                        <span className="flex items-center gap-2">
                                            <span className="min-w-0 truncate">
                                                {job.name}
                                            </span>
                                            <Tag className={status.className}>
                                                {status.label}
                                            </Tag>
                                        </span>
                                    }
                                    secondary={`${t('jobs.list.colLastRun')}: ${formatRelative(job.latestRun?.startedAt ?? job.latestRun?.scheduledAt)}`}
                                    trailing={formatRelative(job.nextRunAt)}
                                    trailingCaption={t('jobs.list.colNextRun')}
                                    onClick={() => props.onOpen(job)}
                                />
                            )
                        }}
                        onLoadMore={() =>
                            table.changePage(table.pagination.pageIndex + 1)
                        }
                    />
                ) : (
                    <DataTable
                        columns={table.columns}
                        data={table.paginatedJobs}
                        loading={props.loading}
                        noData={!props.jobs.length}
                        pagingData={table.pagination}
                        onPaginationChange={table.changePage}
                        onSelectChange={table.changePageSize}
                    />
                )}
            </AdaptiveCard>
            <ConfirmDialog
                isOpen={props.triggerTarget !== null}
                type="warning"
                title={t('jobs.list.runConfirmTitle')}
                confirmText={t('jobs.list.runNow')}
                closable={!props.triggering}
                shouldCloseOnOverlayClick={!props.triggering}
                shouldCloseOnEsc={!props.triggering}
                confirmButtonProps={{
                    loading: props.triggering,
                    disabled: props.triggering || props.disabled,
                }}
                cancelButtonProps={{ disabled: props.triggering }}
                onClose={props.onCancelTrigger}
                onCancel={props.onCancelTrigger}
                onConfirm={props.onConfirmTrigger}
            >
                <p>
                    {t('jobs.list.runConfirmBody', {
                        key: props.triggerTarget?.key ?? '',
                    })}
                </p>
            </ConfirmDialog>
        </>
    )
}
