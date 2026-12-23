import { useCallback, useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { apiGetAllServices } from '@/infrastructure/api/gym/servicesApi'
import {
    apiCancelSession,
    apiCancelSessionSeries,
    apiCreateSessions,
    apiGetCoaches,
    apiGetSessions,
    apiGetSpaces,
    apiMoveSession,
} from '@/infrastructure/api/gym/sessionsApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { fromInputDate, sessionTimes } from './time'
import type { StaffSessionDto } from '@/infrastructure/api/gym/sessionsApi'
import type {
    CancelChoice,
    DateRange,
    SessionEvent,
    SessionFormValues,
    SessionLookups,
    SessionsState,
} from '../interfaces'

const NO_LOOKUPS: SessionLookups = { services: [], spaces: [], coaches: [] }
const STATUS_COLOR = {
    Scheduled: 'blue',
    Done: 'green',
    Cancelled: 'red',
} as const

const pushSuccess = (title: string) =>
    toast.push(<Notification type="success" title={title} />, {
        placement: 'top-center',
    })

export default function useSessions(): SessionsState {
    const { t } = useTranslation()
    const [lookups, setLookups] = useState<SessionLookups | null>(null)
    const [sessions, setSessions] = useState<StaffSessionDto[]>([])
    const [range, setRangeState] = useState<DateRange | null>(null)
    const [isLoading, setIsLoading] = useState(false)
    const [lookupsFailed, setLookupsFailed] = useState(false)
    const [sessionsFailed, setSessionsFailed] = useState(false)
    const [token, setToken] = useState(0)

    const [isDrawerOpen, setDrawerOpen] = useState(false)
    const [selected, setSelected] = useState<StaffSessionDto | null>(null)
    const [isSaving, setIsSaving] = useState(false)
    const [isCancelOpen, setCancelOpen] = useState(false)
    const [isCancelling, setIsCancelling] = useState(false)

    const reload = useCallback(() => setToken((n) => n + 1), [])

    const hasLookups = lookups !== null
    useEffect(() => {
        if (hasLookups) return
        let active = true
        setLookupsFailed(false)
        Promise.all([apiGetAllServices(), apiGetSpaces(), apiGetCoaches()])
            .then(([services, spaces, coaches]) => {
                if (active) setLookups({ services, spaces, coaches })
            })
            .catch(() => {
                if (active) setLookupsFailed(true)
            })
        return () => {
            active = false
        }
    }, [hasLookups, token])

    useEffect(() => {
        if (!range) return
        // Only the answer for the week on screen is kept.
        let active = true
        setIsLoading(true)
        setSessionsFailed(false)
        apiGetSessions(range)
            .then((items) => {
                if (active) setSessions(items)
            })
            .catch(() => {
                if (!active) return
                setSessions([])
                setSessionsFailed(true)
            })
            .finally(() => {
                if (active) setIsLoading(false)
            })
        return () => {
            active = false
        }
    }, [range, token])

    const setRange = useCallback((next: DateRange) => {
        // The calendar reports its range on every render; only a new one should fetch.
        setRangeState((current) =>
            current?.from === next.from && current.to === next.to
                ? current
                : next,
        )
    }, [])

    const events: SessionEvent[] = useMemo(() => {
        const names = new Map(lookups?.services.map((s) => [s.id, s.name]))
        return sessions.map((session) => {
            const booked = t('gymSessions.booked', {
                booked: session.bookedCount,
                capacity: session.capacity,
            })
            const state =
                session.status === 'Scheduled'
                    ? booked
                    : t(`gymSessions.${session.status.toLowerCase()}`)
            return {
                id: session.id,
                title: names.get(session.serviceId) ?? '',
                ...sessionTimes(session),
                extendedProps: {
                    eventColor: STATUS_COLOR[session.status],
                    detail: state,
                },
            }
        })
    }, [sessions, lookups, t])

    const openCreate = useCallback(() => {
        setSelected(null)
        setDrawerOpen(true)
    }, [])

    const openSession = useCallback(
        (id: string) => {
            const session = sessions.find((s) => s.id === id)
            // Past and cancelled sessions cannot be moved or cancelled.
            if (!hasLookups || session?.status !== 'Scheduled') return
            setSelected(session)
            setDrawerOpen(true)
        },
        [sessions, hasLookups],
    )

    const closeDrawer = () => {
        if (!isSaving) setDrawerOpen(false)
    }

    const submit = async (values: SessionFormValues) => {
        setIsSaving(true)
        const common = {
            localDate: fromInputDate(values.date),
            startTime: values.time,
            coachUserId: values.coachUserId || null,
            spaceId: values.spaceId || null,
            capacity: values.capacity ? Number(values.capacity) : null,
        }
        try {
            if (selected) {
                await apiMoveSession(selected.id, {
                    ...common,
                    notifyMembers: values.notifyMembers,
                })
                pushSuccess(t('gymSessions.moved'))
            } else {
                const result = await apiCreateSessions({
                    ...common,
                    serviceId: values.serviceId,
                    repeatUntil: values.repeatUntil
                        ? fromInputDate(values.repeatUntil)
                        : null,
                })
                pushSuccess(
                    t('gymSessions.created', { count: result.sessions.length }),
                )
            }
            setDrawerOpen(false)
            reload()
        } catch (error) {
            // The drawer stays open with the typed values.
            showApiErrorToast(error, t('gymSessions.saveFailed'))
        } finally {
            setIsSaving(false)
        }
    }

    const confirmCancel = async (choice: CancelChoice) => {
        if (!selected) return
        setIsCancelling(true)
        const body = {
            notifyMembers: choice.notifyMembers,
            reason: choice.reason.trim() || null,
        }
        try {
            if (choice.wholeSeries && selected.seriesId) {
                const result = await apiCancelSessionSeries(
                    selected.seriesId,
                    body,
                )
                pushSuccess(
                    t('gymSessions.seriesCancelled', {
                        count: result.sessionsCancelled,
                    }),
                )
            } else {
                const result = await apiCancelSession(selected.id, body)
                pushSuccess(
                    t('gymSessions.sessionCancelled', {
                        count: result.bookingsCancelled,
                    }),
                )
            }
            setCancelOpen(false)
            setDrawerOpen(false)
            reload()
        } catch (error) {
            showApiErrorToast(error, t('gymSessions.cancelFailed'))
        } finally {
            setIsCancelling(false)
        }
    }

    return {
        events,
        lookups: lookups ?? NO_LOOKUPS,
        isReady: hasLookups,
        isLoading,
        hasFailed: lookupsFailed || sessionsFailed,
        retry: reload,
        setRange,
        isDrawerOpen,
        selected,
        openCreate,
        openSession,
        closeDrawer,
        isSaving,
        submit,
        isCancelOpen,
        isCancelling,
        openCancel: () => setCancelOpen(true),
        closeCancel: () => {
            if (!isCancelling) setCancelOpen(false)
        },
        confirmCancel,
    }
}
