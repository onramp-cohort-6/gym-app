import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Input from '@/kit/ui/Input'
import Unavailable from '@/features/gym/shared/Unavailable'
import useBookingRequests from './hooks'
import BookingFilters from './sections/BookingFilters'

/** The gym's booking requests: approve, reject, cancel and record attendance (M3.7). */
const BookingRequests = () => {
    const { t } = useTranslation()
    const page = useBookingRequests()
    const { state, pending } = page
    const kind = pending?.move.kind ?? 'approve'
    const destructive =
        kind === 'reject' || kind === 'cancel' || kind === 'acceptCancel'

    if (page.unavailable) {
        return <Unavailable title={t('gym.bookings.title')} />
    }

    return (
        <>
            <ListPage
                title={t('gym.bookings.title')}
                state={state}
                columns={page.columns}
                rowActions={page.rowActions}
                filtersSlot={
                    <BookingFilters
                        filters={state.filters}
                        services={page.services}
                        onChange={state.setFilters}
                        onClearLinked={page.clearLinkedFilter}
                    />
                }
                renderForm={() => null}
            />
            <ConfirmDialog
                isOpen={page.isConfirmOpen}
                type={destructive ? 'danger' : 'info'}
                title={t(`gym.bookings.confirmTitle.${kind}`)}
                confirmText={t(`gym.bookings.moves.${kind}`)}
                cancelText={t('gym.bookings.back')}
                confirmButtonProps={{
                    loading: page.isSaving,
                    disabled: page.isSaving,
                }}
                cancelButtonProps={{ disabled: page.isSaving }}
                onClose={page.close}
                onCancel={page.close}
                onConfirm={page.confirm}
            >
                <p className="mb-3">
                    {t('gym.bookings.confirmMessage', {
                        member: pending?.booking.member.displayName,
                        service: pending?.booking.serviceName,
                    })}
                </p>
                <Input
                    textArea
                    className="w-full"
                    maxLength={500}
                    aria-label={t('gym.bookings.staffNote')}
                    placeholder={t('gym.bookings.staffNote')}
                    value={page.note}
                    onChange={(event) => page.setNote(event.target.value)}
                />
            </ConfirmDialog>
        </>
    )
}

export default BookingRequests
