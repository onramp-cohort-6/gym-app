import useActivityLogState from './hooks'
import LogAction from './sections/LogAction'
import Log from './sections/Log'
import Container from '@/kit/shared/Container'

const AccountActivityLog = () => {
    const state = useActivityLogState()

    return (
        <Container>
            <h3 className="mb-6">Activity Log</h3>
            <LogAction
                isAdmin={state.isAdmin}
                selectedTypes={state.selectedTypes}
                showMentionedOnly={state.showMentionedOnly}
                userFilter={state.userFilter}
                onFilterChange={state.handleFilterChange}
                onCheckboxChange={state.handleCheckboxChange}
                onUserFilterChange={state.setUserFilter}
            />
            <Log
                isAdmin={state.isAdmin}
                isLoading={state.isLoading}
                loadable={state.loadable}
                activities={state.activities}
                selectedTypes={state.selectedTypes}
                userFilter={state.userFilter}
                onLoadMore={state.handleLoadMore}
            />
        </Container>
    )
}

export default AccountActivityLog
