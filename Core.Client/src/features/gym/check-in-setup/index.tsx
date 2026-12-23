import { useTranslation } from 'react-i18next'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Container from '@/kit/shared/Container'
import useCheckInSetup from './hooks'
import JoinCodeCard from './sections/JoinCodeCard'
import PrintPoster from './sections/PrintPoster'
import QrCard from './sections/QrCard'

/** The gym's check-in QR (printable) and join code (M4.3). */
const CheckInSetup = () => {
    const { t } = useTranslation()
    const state = useCheckInSetup()
    const rotating = state.pending === 'rotateQr'

    return (
        <Container>
            <h3 className="mb-6">{t('gym.checkIn.title')}</h3>
            <div className="grid gap-4 lg:grid-cols-2">
                <QrCard
                    qr={state.qr}
                    onPrint={state.print}
                    onRotate={() => state.ask('rotateQr')}
                    onRetry={state.reload}
                />
                <JoinCodeCard
                    joinCode={state.joinCode}
                    canRegenerate={state.canRegenerateJoinCode}
                    onRegenerate={() => state.ask('newJoinCode')}
                    onRetry={state.reload}
                />
            </div>
            {state.qr.data && (
                <PrintPoster
                    gymName={state.qr.data.gymName}
                    qrToken={state.qr.data.qrToken}
                />
            )}
            <ConfirmDialog
                isOpen={state.isConfirmOpen}
                type="danger"
                title={t(
                    rotating
                        ? 'gym.checkIn.rotateTitle'
                        : 'gym.checkIn.newJoinCodeTitle',
                )}
                confirmText={t(
                    rotating ? 'gym.checkIn.rotate' : 'gym.checkIn.newJoinCode',
                )}
                cancelText={t('gym.checkIn.cancel')}
                confirmButtonProps={{
                    loading: state.isSaving,
                    disabled: state.isSaving,
                }}
                cancelButtonProps={{ disabled: state.isSaving }}
                onClose={state.cancel}
                onCancel={state.cancel}
                onConfirm={state.confirm}
            >
                <p>
                    {t(
                        rotating
                            ? 'gym.checkIn.rotateMessage'
                            : 'gym.checkIn.newJoinCodeMessage',
                    )}
                </p>
            </ConfirmDialog>
        </Container>
    )
}

export default CheckInSetup
