import { useTranslation } from 'react-i18next'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Container from '@/kit/shared/Container'
import useAdjustPoints from './hooks'
import MemberPanel from './sections/MemberPanel'
import MemberSearch from './sections/MemberSearch'

/** Add or remove a member's points, with a reason (M4.9). */
const AdjustPoints = () => {
    const { t } = useTranslation()
    const state = useAdjustPoints()

    return (
        <Container>
            <h3 className="mb-6">{t('gym.points.adjustTitle')}</h3>
            <div className="grid items-start gap-4 lg:grid-cols-2">
                <MemberSearch state={state} />
                <MemberPanel state={state} />
            </div>
            <ConfirmDialog
                isOpen={state.isConfirmOpen}
                type="info"
                title={t('gym.points.confirmTitle')}
                confirmText={t('gym.points.adjust')}
                cancelText={t('gym.points.cancel')}
                confirmButtonProps={{
                    loading: state.isSaving,
                    disabled: state.isSaving,
                }}
                cancelButtonProps={{ disabled: state.isSaving }}
                onClose={state.close}
                onCancel={state.close}
                onConfirm={state.confirm}
            >
                <p>
                    {t('gym.points.confirmMessage', {
                        amount: state.confirmAmount,
                        member: state.member?.displayName,
                    })}
                </p>
            </ConfirmDialog>
        </Container>
    )
}

export default AdjustPoints
