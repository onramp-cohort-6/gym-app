import { useTranslation } from 'react-i18next'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Container from '@/kit/shared/Container'
import DataTable from '@/kit/shared/DataTable'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Select from '@/kit/ui/Select'
import DecisionDialog from './DecisionDialog'
import type { CandidatesProps } from '../interfaces'

const Candidates = ({ candidates }: CandidatesProps) => {
    const { t } = useTranslation()
    const { list, filters, statusOptions, ruleOptions, selectedCount } =
        candidates

    return (
        <Container>
            <h3 className="mb-4">{t('comeback.cases.title')}</h3>
            <AdaptiveCard>
                <div className="mb-4 flex flex-wrap items-center gap-2">
                    <Select
                        className="min-w-48"
                        isSearchable={false}
                        aria-label={t('comeback.status')}
                        options={statusOptions}
                        value={statusOptions.find(
                            (o) => o.value === filters.status,
                        )}
                        onChange={(o) =>
                            candidates.setFilters({
                                status: (o?.value ??
                                    '') as typeof filters.status,
                            })
                        }
                    />
                    <Select
                        className="min-w-48"
                        isSearchable={false}
                        aria-label={t('comeback.cases.rule')}
                        options={ruleOptions}
                        value={ruleOptions.find(
                            (o) => o.value === filters.ruleId,
                        )}
                        onChange={(o) =>
                            candidates.setFilters({ ruleId: o?.value ?? '' })
                        }
                    />
                    {selectedCount > 0 && (
                        <div className="flex flex-wrap items-center gap-2 ms-auto">
                            <span className="text-sm">
                                {t('comeback.cases.selected', {
                                    selected: selectedCount,
                                })}
                            </span>
                            <Button
                                size="sm"
                                variant="plain"
                                onClick={candidates.clearSelection}
                            >
                                {t('comeback.cases.clear')}
                            </Button>
                            <Button
                                size="sm"
                                onClick={() => candidates.ask('reject')}
                            >
                                {t('comeback.cases.reject')}
                            </Button>
                            <Button
                                size="sm"
                                variant="solid"
                                onClick={() => candidates.ask('approve')}
                            >
                                {t('comeback.cases.approve')}
                            </Button>
                        </div>
                    )}
                </div>
                {list.error !== null && !list.isLoading ? (
                    <Alert
                        showIcon
                        type="danger"
                        title={t('comeback.cases.loadFailed')}
                    >
                        <Button size="sm" onClick={list.reload}>
                            {t('comeback.retry')}
                        </Button>
                    </Alert>
                ) : (
                    <DataTable
                        selectable={candidates.selectable}
                        columns={candidates.columns}
                        data={list.items}
                        loading={list.isLoading}
                        noData={!list.isLoading && list.items.length === 0}
                        pageSizes={[10, 20, 50, 100]}
                        pagingData={{
                            total: list.totalCount,
                            pageIndex: list.page,
                            pageSize: list.pageSize,
                        }}
                        checkboxChecked={candidates.isSelected}
                        indeterminateCheckboxChecked={(rows) =>
                            rows.length > 0 &&
                            rows.every((row) =>
                                candidates.isSelected(row.original),
                            )
                        }
                        onCheckBoxChange={(checked, row) =>
                            candidates.select(checked, [row])
                        }
                        onIndeterminateCheckBoxChange={(checked, rows) =>
                            candidates.select(
                                checked,
                                rows.map((row) => row.original),
                            )
                        }
                        onPaginationChange={list.setPage}
                        onSelectChange={candidates.setPageSize}
                    />
                )}
            </AdaptiveCard>
            <DecisionDialog candidates={candidates} />
        </Container>
    )
}

export default Candidates
