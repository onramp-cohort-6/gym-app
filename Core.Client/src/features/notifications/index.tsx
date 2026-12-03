import useNotificationsState from './hooks'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Button from '@/kit/ui/Button'
import NotificationsFilterBar from './sections/NotificationsFilterBar'
import NotificationsTable from './sections/NotificationsTable'

const Notifications = () => {
    const state = useNotificationsState()

    return (
        <Container>
            <div className="flex items-center justify-between mb-4">
                <div>
                    <h3>Notifications</h3>
                    <div className="text-sm text-gray-500 dark:text-gray-300">
                        Unread: {state.unreadCount}
                    </div>
                </div>
                <Button
                    variant="solid"
                    onClick={() => void state.handleMarkAllRead()}
                >
                    Mark all as read
                </Button>
            </div>

            <AdaptiveCard>
                <div className="mb-4">
                    <NotificationsFilterBar
                        filter={state.filter}
                        onChange={state.handleFilterChange}
                    />
                </div>

                <NotificationsTable
                    notifications={state.notifications}
                    total={state.total}
                    loading={state.loading}
                    tableData={state.tableData}
                    onPageChange={state.handlePageChange}
                    onMarkRead={(id) => void state.handleMarkRead(id)}
                    onArchive={(id) => void state.handleArchive(id)}
                    onDelete={(id) => void state.handleDelete(id)}
                />
            </AdaptiveCard>
        </Container>
    )
}

export default Notifications
