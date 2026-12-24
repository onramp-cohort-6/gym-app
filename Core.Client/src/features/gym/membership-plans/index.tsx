import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Unavailable from '@/features/gym/shared/Unavailable'
import useMembershipPlans from './hooks'
import PlanForm from './sections/PlanForm'

/** The gym's membership plans: create, edit and archive (M2.1). */
const MembershipPlans = () => {
    const { t } = useTranslation()
    const { state, columns, rowActions, archive, currency, unavailable } =
        useMembershipPlans()

    if (unavailable) {
        return <Unavailable title={t('gym.plans.title')} />
    }

    return (
        <>
            <ListPage
                title={t('gym.plans.title')}
                state={state}
                columns={columns}
                rowActions={rowActions}
                renderForm={(context) => (
                    <PlanForm {...context} currency={currency} />
                )}
            />
            <ConfirmDialog
                isOpen={archive.isOpen}
                type="warning"
                title={t('gym.plans.archiveTitle')}
                confirmText={t('gym.plans.archive')}
                cancelText={t('gym.plans.cancel')}
                confirmButtonProps={{
                    loading: archive.isSaving,
                    disabled: archive.isSaving,
                }}
                cancelButtonProps={{ disabled: archive.isSaving }}
                onClose={archive.close}
                onCancel={archive.close}
                onConfirm={archive.confirm}
            >
                <p>
                    {t('gym.plans.archiveMessage', {
                        name: archive.plan?.name,
                    })}
                </p>
            </ConfirmDialog>
        </>
    )
}

export default MembershipPlans
