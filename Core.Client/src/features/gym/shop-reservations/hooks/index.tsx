import { createElement, useCallback, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import useListPage from '@/components/ListPage/hooks/useListPage'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { Notification, toast } from '@/kit/ui'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import {
    apiCancelReservation,
    apiFulfilReservation,
    apiGetShopReservations,
} from '@/infrastructure/api/gym/shopApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import type { ColumnDef } from '@tanstack/react-table'
import type { StaffReservationDto } from '@/infrastructure/api/gym/shopApi'
import type {
    PendingReservationAction,
    ReservationFilters,
    ShopReservationsState,
} from '../interfaces'

// The queue opens on what still has to be handed over.
const INITIAL_FILTERS: ReservationFilters = { status: 'Reserved' }

const formatWhen = (value: string) => parseTimestamp(value).toLocaleString()

export default function useShopReservations(): ShopReservationsState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const [pending, setPending] = useState<PendingReservationAction | null>(
        null,
    )
    const [isConfirmOpen, setIsConfirmOpen] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const inFlight = useRef(false)

    const state = useListPage<StaffReservationDto, never, ReservationFilters>({
        getId: (reservation) => reservation.id,
        getName: (reservation) => reservation.reservationNumber,
        initialFilters: INITIAL_FILTERS,
        fetchPage: ({ page, pageSize, filters }) =>
            track(
                apiGetShopReservations({
                    page,
                    pageSize,
                    status: filters.status || undefined,
                }),
            ),
    })
    const { reload } = state.list

    const ask = useCallback(
        (
            kind: PendingReservationAction['kind'],
            reservation: StaffReservationDto,
        ) => {
            setPending({ kind, reservation })
            setIsConfirmOpen(true)
        },
        [],
    )

    const rowActions = useCallback(
        (reservation: StaffReservationDto) =>
            reservation.status === 'Reserved' && (
                <>
                    <Button
                        size="sm"
                        variant="solid"
                        onClick={() => ask('fulfil', reservation)}
                    >
                        {t('gym.reservations.fulfil')}
                    </Button>
                    <Button
                        size="sm"
                        onClick={() => ask('cancel', reservation)}
                    >
                        {t('gym.reservations.cancelShort')}
                    </Button>
                </>
            ),
        [ask, t],
    )

    const close = useCallback(() => {
        if (!inFlight.current) setIsConfirmOpen(false)
    }, [])

    const confirm = useCallback(async () => {
        if (!pending || inFlight.current) return
        inFlight.current = true
        setIsSaving(true)
        const fulfilling = pending.kind === 'fulfil'
        try {
            const action = fulfilling
                ? apiFulfilReservation
                : apiCancelReservation
            await action(pending.reservation.id)
            toast.push(
                createElement(Notification, {
                    type: 'success',
                    title: t(
                        fulfilling
                            ? 'gym.reservations.fulfilled'
                            : 'gym.reservations.cancelled',
                    ),
                }),
                { placement: 'top-center' },
            )
            setIsConfirmOpen(false)
            reload()
        } catch (error) {
            showApiErrorToast(error, t('gym.reservations.failed'))
        } finally {
            inFlight.current = false
            setIsSaving(false)
        }
    }, [pending, reload, t])

    const columns: ColumnDef<StaffReservationDto>[] = useMemo(
        () => [
            {
                id: 'number',
                header: t('gym.reservations.number'),
                cell: ({ row }) => (
                    <span dir="ltr">{row.original.reservationNumber}</span>
                ),
            },
            {
                id: 'member',
                header: t('gym.reservations.member'),
                cell: ({ row }) => row.original.memberName,
            },
            {
                id: 'item',
                header: t('gym.reservations.item'),
                cell: ({ row }) =>
                    `${row.original.itemName} × ${row.original.quantity}`,
            },
            {
                id: 'payment',
                header: t('gym.reservations.payment'),
                cell: ({ row }) =>
                    row.original.payWith === 'Points'
                        ? t('gym.reservations.points', {
                              count: row.original.pointsSpent,
                          })
                        : t('gym.reservations.dueAtCounter', {
                              amount: row.original.amountDue,
                          }),
            },
            {
                id: 'expires',
                header: t('gym.reservations.expires'),
                cell: ({ row }) => formatWhen(row.original.expiresAt),
            },
            {
                id: 'status',
                header: t('gym.shop.status'),
                cell: ({ row }) => (
                    <Tag>
                        {t(`gym.reservations.status.${row.original.status}`)}
                    </Tag>
                ),
            },
        ],
        [t],
    )

    return {
        state,
        columns,
        rowActions,
        unavailable,
        pending,
        isConfirmOpen,
        isSaving,
        close,
        confirm: () => void confirm(),
    }
}
