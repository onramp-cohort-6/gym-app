import useNotificationsSentState from './hooks'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import SentNotificationsTable from './sections/SentNotificationsTable'
import SentNotificationDetail from './sections/SentNotificationDetail'

const NotificationsSent = () => {
    const state = useNotificationsSentState()

    return (
        <Container>
            <div className="mb-4">
                <h3>Sent Notifications</h3>
            </div>

            <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
                <AdaptiveCard className="lg:col-span-2">
                    <SentNotificationsTable
                        notifications={state.notifications}
                        loading={state.loading}
                        onView={(id) => void state.handleSelectRow(id)}
                        onDelete={(id) => void state.handleDelete(id)}
                    />
                </AdaptiveCard>

                <AdaptiveCard>
                    <SentNotificationDetail
                        open={Boolean(state.selectedId)}
                        loading={state.detailLoading}
                        detail={state.detail}
                        onClose={state.handleCloseDetail}
                    />
                </AdaptiveCard>
            </div>
        </Container>
    )
}

export default NotificationsSent
