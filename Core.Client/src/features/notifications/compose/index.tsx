import useNotificationsComposeState from './hooks'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import ComposeForm from './sections/ComposeForm'

const NotificationsCompose = () => {
    const state = useNotificationsComposeState()

    return (
        <Container>
            <div className="mb-4">
                <h3>Compose Notification</h3>
            </div>

            <AdaptiveCard>
                <ComposeForm
                    isSubmitting={state.isSubmitting}
                    workspaces={state.workspaces}
                    users={state.users}
                    isGymScoped={state.isGymScoped}
                    gymWorkspaceId={state.gymWorkspaceId}
                    gymMembers={state.gymMembers}
                    deliveryChannels={state.deliveryChannels}
                    onSubmit={(data) => void state.handleSubmit(data)}
                />
            </AdaptiveCard>
        </Container>
    )
}

export default NotificationsCompose
