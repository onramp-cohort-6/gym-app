import useActivityLogState from './hooks'
import ActivityFiltersSection from './sections/ActivityFiltersSection'
import ActivityTableSection from './sections/ActivityTableSection'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'

const ActivityLog = () => {
    const state = useActivityLogState()

    return (
        <Container>
            <div className="flex items-center justify-between mb-4">
                <h3>Activity Log</h3>
            </div>

            <ActivityFiltersSection
                filtersOpen={state.filtersOpen}
                filters={state.filters}
                onApply={state.handleApplyFilters}
                onClear={state.handleClearFilters}
                onToggle={state.handleToggleFilters}
            />

            <AdaptiveCard>
                <ActivityTableSection
                    logs={state.logs}
                    total={state.total}
                    loading={state.loading}
                    tableData={state.tableData}
                    onSort={state.handleSort}
                    onPageChange={state.handlePageChange}
                    onPageSizeChange={state.handlePageSizeChange}
                />
            </AdaptiveCard>
        </Container>
    )
}

export default ActivityLog
