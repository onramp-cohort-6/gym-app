import { PiPlusDuotone } from 'react-icons/pi'
import { useTranslation } from 'react-i18next'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Container from '@/kit/shared/Container'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Drawer from '@/kit/ui/Drawer'
import Spinner from '@/kit/ui/Spinner'
import useSessions from './hooks'
import CancelSessionDialog from './sections/CancelSessionDialog'
import SessionCalendar from './sections/SessionCalendar'
import SessionForm from './sections/SessionForm'

const Sessions = () => {
    const { t } = useTranslation()
    const state = useSessions()

    return (
        <Container>
            <div className="flex items-center justify-between mb-4">
                <h3>{t('gymSessions.title')}</h3>
                <Button
                    variant="solid"
                    icon={<PiPlusDuotone />}
                    disabled={!state.isReady}
                    onClick={state.openCreate}
                >
                    {t('gymSessions.add')}
                </Button>
            </div>
            <AdaptiveCard>
                {state.hasFailed && (
                    <Alert
                        showIcon
                        className="mb-4"
                        type="danger"
                        title={t('gymSessions.loadFailed')}
                    >
                        <Button size="sm" onClick={state.retry}>
                            {t('gymSessions.retry')}
                        </Button>
                    </Alert>
                )}
                {state.isLoading && <Spinner className="mb-2" />}
                <SessionCalendar
                    events={state.events}
                    onRangeChange={state.setRange}
                    onSelect={state.openSession}
                />
            </AdaptiveCard>

            <Drawer
                isOpen={state.isDrawerOpen}
                width={480}
                title={t(
                    state.selected
                        ? 'gymSessions.editTitle'
                        : 'gymSessions.createTitle',
                )}
                onClose={state.closeDrawer}
                onRequestClose={state.closeDrawer}
            >
                {state.isDrawerOpen && (
                    <SessionForm
                        session={state.selected}
                        lookups={state.lookups}
                        isSaving={state.isSaving}
                        onSubmit={state.submit}
                        onClose={state.closeDrawer}
                        onCancelSession={state.openCancel}
                    />
                )}
            </Drawer>

            {state.isCancelOpen && (
                <CancelSessionDialog
                    isOpen
                    hasSeries={Boolean(state.selected?.seriesId)}
                    isCancelling={state.isCancelling}
                    onConfirm={state.confirmCancel}
                    onClose={state.closeCancel}
                />
            )}
        </Container>
    )
}

export default Sessions
