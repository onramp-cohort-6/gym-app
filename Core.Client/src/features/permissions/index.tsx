import usePermissionsState from './hooks'
import AllPermissionsSection from './sections/AllPermissionsSection'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'

const Permissions = () => {
    const state = usePermissionsState()

    return (
        <Container>
            <div className="flex items-center justify-between mb-4">
                <h3>Permissions</h3>
            </div>
            <AdaptiveCard>
                <AllPermissionsSection
                    permissions={state.permissions}
                    total={state.total}
                    tableData={state.tableData}
                    loading={state.loading}
                    onSearch={state.handleSearch}
                    onSort={state.handleSort}
                    onPageChange={state.handlePageChange}
                    onPageSizeChange={state.handlePageSizeChange}
                />
            </AdaptiveCard>
        </Container>
    )
}

export default Permissions
