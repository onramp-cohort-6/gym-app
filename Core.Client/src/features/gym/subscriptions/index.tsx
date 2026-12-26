import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Unavailable from '@/features/gym/shared/Unavailable'
import useSubscriptions from './hooks'
import AssignForm from './sections/AssignForm'
import StatusFilter from './sections/StatusFilter'

/** Members' subscriptions: assign a plan, freeze, cancel and renew (M2.2). */
const Subscriptions = () => {
    const { t } = useTranslation()
    const { state, columns, rowActions, confirmation, form, unavailable } =
        useSubscriptions()
    const { pending } = confirmation
    const kind = pending?.kind ?? 'freeze'

    if (unavailable) {
        return <Unavailable title={t('gym.subscriptions.title')} />
    }

    return (
        <>
            <ListPage
                title={t('gym.subscriptions.title')}
                state={state}
                columns={columns}
                rowActions={rowActions}
                searchable={false}
                filtersSlot={
                    <StatusFilter
                        value={state.filters.status}
                        onChange={(status) => state.setFilters({ status })}
                    />
                }
                renderForm={(context) => <AssignForm {...context} {...form} />}
            />
            <ConfirmDialog
                isOpen={confirmation.isOpen}
                type={kind === 'cancel' ? 'danger' : 'info'}
                title={t(`gym.subscriptions.${kind}.title`)}
                confirmText={t(`gym.subscriptions.${kind}.confirm`)}
                cancelText={t('gym.subscriptions.back')}
                confirmButtonProps={{
                    loading: confirmation.isSaving,
                    disabled: confirmation.isSaving,
                }}
                cancelButtonProps={{ disabled: confirmation.isSaving }}
                onClose={confirmation.close}
                onCancel={confirmation.close}
                onConfirm={confirmation.confirm}
            >
                <p>
                    {t(`gym.subscriptions.${kind}.message`, {
                        member: pending?.subscription.member.displayName,
                        plan: pending?.subscription.planName,
                    })}
                </p>
            </ConfirmDialog>
        </>
    )
}

export default Subscriptions
