import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Spinner from '@/kit/ui/Spinner'
import Container from '@/kit/shared/Container'
import useGeneralChat from './hooks'
import HideDialog from './sections/HideDialog'
import MessageList from './sections/MessageList'

/** Staff moderation of the gym's General channel (M8.7). */
const GeneralChat = () => {
    const { t } = useTranslation()
    const state = useGeneralChat()

    return (
        <Container>
            <div className="mb-6 flex flex-wrap items-center justify-between gap-2">
                <h3>{t('gym.generalChat.title')}</h3>
                <Button
                    size="sm"
                    loading={state.isRefreshing}
                    disabled={state.isRefreshing}
                    onClick={state.refresh}
                >
                    {t('gym.generalChat.refresh')}
                </Button>
            </div>
            <Card>
                {state.channelName && (
                    <h5 className="mb-2" dir="auto">
                        {state.channelName}
                    </h5>
                )}
                {state.status === 'loading' && <Spinner size={32} />}
                {state.status === 'unavailable' && (
                    <p className="text-sm">
                        {t('gym.generalChat.unavailable')}
                    </p>
                )}
                {state.status === 'noChannel' && (
                    <p className="text-sm">{t('gym.generalChat.noChannel')}</p>
                )}
                {state.status === 'error' && (
                    <p className="text-sm">{t('gym.generalChat.loadFailed')}</p>
                )}
                {state.status === 'ready' &&
                    (state.messages.length === 0 ? (
                        <p className="text-sm">{t('gym.generalChat.empty')}</p>
                    ) : (
                        <MessageList
                            messages={state.messages}
                            restoringId={state.restoringId}
                            onHide={state.askHide}
                            onRestore={state.restore}
                        />
                    ))}
                {state.status === 'ready' && state.hasOlder && (
                    <div className="mt-4 flex justify-center">
                        <Button
                            size="sm"
                            loading={state.isLoadingOlder}
                            disabled={
                                state.isLoadingOlder || state.isRefreshing
                            }
                            onClick={state.loadOlder}
                        >
                            {t('gym.generalChat.loadOlder')}
                        </Button>
                    </div>
                )}
            </Card>
            <HideDialog
                isOpen={state.isHideOpen}
                message={state.hiding}
                reason={state.reason}
                isSaving={state.isSaving}
                onReasonChange={state.setReason}
                onCancel={state.cancelHide}
                onConfirm={state.confirmHide}
            />
        </Container>
    )
}

export default GeneralChat
