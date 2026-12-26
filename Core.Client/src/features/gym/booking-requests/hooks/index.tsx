import {
    createElement,
    useCallback,
    useEffect,
    useMemo,
    useRef,
    useState,
} from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { ApiError } from '@/core'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { Notification, toast } from '@/kit/ui'
import Button from '@/kit/ui/Button'
import Tag from '@/kit/ui/Tag'
import {
    apiGetBookings,
    apiGetBookingServices,
    apiSetBookingStatus,
} from '@/infrastructure/api/gym/bookingApi'
import {
    formatGymDate,
    parseGymDate,
    parseTimestamp,
} from '@/infrastructure/api/gym/dates'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { showBookingErrorToast } from './errorToast'
import { movesFor } from './moves'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    BookingServiceOption,
    StaffBookingDto,
} from '@/infrastructure/api/gym/bookingApi'
import type {
    BookingFilters,
    BookingMove,
    BookingRequestsState,
    PendingBookingMove,
} from '../interfaces'

/** The day the user picked, as the API's gym-local date. */
const toQueryDate = (date: Date | null) =>
    date
        ? formatGymDate({
              year: date.getFullYear(),
              month: date.getMonth() + 1,
              day: date.getDate(),
          })
        : undefined

const formatDay = (value: string) => {
    const { year, month, day } = parseGymDate(value)
    return new Date(year, month - 1, day).toLocaleDateString()
}

export default function useBookingRequests(): BookingRequestsState {
    const { t } = useTranslation()
    const [searchParams, setSearchParams] = useSearchParams()
    const sessionId = searchParams.get('sessionId') ?? ''
    const userId = searchParams.get('userId') ?? ''
    const { unavailable, track } = useUnavailable()
    const [services, setServices] = useState<BookingServiceOption[]>([])
    const [pending, setPending] = useState<PendingBookingMove | null>(null)
    // Kept apart from `pending` so the dialog keeps its wording while it closes.
    const [isConfirmOpen, setIsConfirmOpen] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const [note, setNote] = useState('')
    const inFlight = useRef(false)

    // The page opens on the requests that wait for an answer. A link to one session or member shows all.
    const [initialFilters] = useState<BookingFilters>(() => ({
        status: sessionId || userId ? '' : 'Requested',
        from: null,
        to: null,
        serviceId: '',
        sessionId,
        userId,
    }))

    const state = useListPage<StaffBookingDto, never, BookingFilters>({
        getId: (booking) => booking.id,
        getName: (booking) => booking.member.displayName,
        initialFilters,
        labels: {
            searchPlaceholder: t('gym.bookings.search'),
            loadFailed: t('gym.bookings.loadFailed'),
            retry: t('gym.bookings.retry'),
        },
        fetchPage: ({ page, pageSize, search, filters }) =>
            track(
                apiGetBookings({
                    page,
                    pageSize,
                    search,
                    status: filters.status || undefined,
                    from: toQueryDate(filters.from),
                    to: toQueryDate(filters.to),
                    serviceId: filters.serviceId || undefined,
                    sessionId: filters.sessionId || undefined,
                    userId: filters.userId || undefined,
                }),
            ),
    })
    const { setFilters } = state
    const { reload } = state.list

    useEffect(() => {
        setFilters({ sessionId, userId })
    }, [sessionId, userId, setFilters])

    useEffect(() => {
        let cancelled = false
        apiGetBookingServices()
            .then((options) => !cancelled && setServices(options))
            // The list still works; only the service filter stays empty.
            .catch(() => undefined)
        return () => {
            cancelled = true
        }
    }, [])

    const clearLinkedFilter = useCallback(
        (key: 'sessionId' | 'userId') =>
            setSearchParams(
                (params) => {
                    params.delete(key)
                    return params
                },
                { replace: true },
            ),
        [setSearchParams],
    )

    const ask = useCallback((move: BookingMove, booking: StaffBookingDto) => {
        setPending({ move, booking })
        setNote('')
        setIsConfirmOpen(true)
    }, [])

    const rowActions = useCallback(
        (booking: StaffBookingDto) => (
            <div className="flex min-w-48 flex-wrap justify-end gap-1">
                {movesFor(booking).map((move) => (
                    <Button
                        key={move.kind}
                        size="sm"
                        variant={
                            move.kind === 'approve' ||
                            move.kind === 'acceptCancel'
                                ? 'solid'
                                : 'default'
                        }
                        onClick={() => ask(move, booking)}
                    >
                        {t(`gym.bookings.moves.${move.kind}`)}
                    </Button>
                ))}
            </div>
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
        try {
            await apiSetBookingStatus(pending.booking.id, {
                status: pending.move.target,
                note: note.trim() || null,
            })
            toast.push(
                createElement(Notification, {
                    type: 'success',
                    title: t('gym.bookings.saved'),
                }),
                { placement: 'top-center' },
            )
            setIsConfirmOpen(false)
            reload()
        } catch (error) {
            if (error instanceof ApiError && error.code) {
                // The booking or its session is not what the row showed: close and read the list again.
                showBookingErrorToast(error, t)
                setIsConfirmOpen(false)
                reload()
            } else {
                showApiErrorToast(error, t('gym.bookings.failed'))
            }
        } finally {
            inFlight.current = false
            setIsSaving(false)
        }
    }, [pending, note, reload, t])

    const columns: ColumnDef<StaffBookingDto>[] = useMemo(
        () => [
            {
                id: 'member',
                header: t('gym.bookings.member'),
                cell: ({ row }) => (
                    <div>
                        <div>{row.original.member.displayName}</div>
                        {row.original.note && (
                            <div className="max-w-56 text-xs">
                                {row.original.note}
                            </div>
                        )}
                    </div>
                ),
            },
            {
                id: 'service',
                header: t('gym.bookings.service'),
                cell: ({ row }) => (
                    <div>
                        <div>{row.original.serviceName}</div>
                        <div className="text-xs">{row.original.coachName}</div>
                    </div>
                ),
            },
            {
                id: 'when',
                header: t('gym.bookings.when'),
                cell: ({ row }) => (
                    <span className="whitespace-nowrap">
                        {formatDay(row.original.localDate)}{' '}
                        <span dir="ltr">{row.original.localStartTime}</span>
                    </span>
                ),
            },
            {
                id: 'status',
                header: t('gym.bookings.statusHeader'),
                cell: ({ row }) => (
                    <Tag>{t(`gym.bookings.status.${row.original.status}`)}</Tag>
                ),
            },
            {
                id: 'decided',
                header: t('gym.bookings.decided'),
                cell: ({ row }) => {
                    const { decidedByName, decidedAt } = row.original
                    if (!decidedByName && !decidedAt) return '—'
                    return (
                        <div>
                            <div>{decidedByName}</div>
                            {decidedAt && (
                                <div className="text-xs">
                                    {parseTimestamp(decidedAt).toLocaleString()}
                                </div>
                            )}
                        </div>
                    )
                },
            },
        ],
        [t],
    )

    return {
        state,
        columns,
        rowActions,
        services,
        unavailable,
        pending,
        isConfirmOpen,
        isSaving,
        note,
        setNote,
        clearLinkedFilter,
        close,
        confirm: () => void confirm(),
    }
}
