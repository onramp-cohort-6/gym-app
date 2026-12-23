import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Unavailable from '@/features/gym/shared/Unavailable'
import useShopReservations from './hooks'
import StatusFilter from './sections/StatusFilter'

/** The shop's reservation queue: hand over or cancel (M6.6). */
const ShopReservations = () => {
    const { t } = useTranslation()
    const page = useShopReservations()
    const { state, pending } = page
    const cancelling = pending?.kind === 'cancel'

    if (page.unavailable) {
        return <Unavailable title={t('gym.reservations.title')} />
    }

    return (
        <>
            <ListPage
                title={t('gym.reservations.title')}
                state={state}
                columns={page.columns}
                rowActions={page.rowActions}
                searchable={false}
                filtersSlot={
                    <StatusFilter
                        value={state.filters.status}
                        onChange={(status) => state.setFilters({ status })}
                    />
                }
                renderForm={() => null}
            />
            <ConfirmDialog
                isOpen={page.isConfirmOpen}
                type={cancelling ? 'danger' : 'info'}
                title={t(
                    cancelling
                        ? 'gym.reservations.cancelTitle'
                        : 'gym.reservations.fulfilTitle',
                )}
                confirmText={t(
                    cancelling
                        ? 'gym.reservations.cancelReservation'
                        : 'gym.reservations.fulfil',
                )}
                cancelText={t('gym.reservations.back')}
                confirmButtonProps={{
                    loading: page.isSaving,
                    disabled: page.isSaving,
                }}
                cancelButtonProps={{ disabled: page.isSaving }}
                onClose={page.close}
                onCancel={page.close}
                onConfirm={page.confirm}
            >
                <p>
                    {t(
                        cancelling
                            ? 'gym.reservations.cancelMessage'
                            : 'gym.reservations.fulfilMessage',
                        {
                            number: pending?.reservation.reservationNumber,
                            member: pending?.reservation.memberName,
                        },
                    )}
                </p>
            </ConfirmDialog>
        </>
    )
}

export default ShopReservations
