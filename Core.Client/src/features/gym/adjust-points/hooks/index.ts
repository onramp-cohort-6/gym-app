import { createElement, useCallback, useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ForbiddenError, NotImplementedError } from '@/core'
import { Notification, toast } from '@/kit/ui'
import { apiLookupGymMembers } from '@/infrastructure/api/gym/gymAdminApi'
import {
    apiAdjustMemberPoints,
    apiGetMemberPoints,
} from '@/infrastructure/api/gym/pointsApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type { MemberLookupDto } from '@/infrastructure/api/gym/gymAdminApi'
import type {
    MemberPointsDto,
    PointTransactionDto,
} from '@/infrastructure/api/gym/pointsApi'
import type { AdjustPointsState } from '../interfaces'

export default function useAdjustPoints(): AdjustPointsState {
    const { t } = useTranslation()
    const [search, setSearch] = useState('')
    const [matches, setMatches] = useState<MemberLookupDto[]>([])
    const [searchError, setSearchError] = useState('')
    const [member, setMember] = useState<MemberLookupDto | null>(null)
    const [points, setPoints] = useState<MemberPointsDto | null>(null)
    const [transactions, setTransactions] = useState<PointTransactionDto[]>([])
    const [cursor, setCursor] = useState<string | null>(null)
    const [loadError, setLoadError] = useState('')
    const [amount, setAmount] = useState('')
    const [reason, setReason] = useState('')
    const [formError, setFormError] = useState('')
    // Kept apart from the form so the dialog keeps its wording while it closes.
    const [confirmAmount, setConfirmAmount] = useState('')
    const [isConfirmOpen, setIsConfirmOpen] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const inFlight = useRef(false)
    const current = useRef('')
    // One key per adjustment as typed: a retry reuses it, a changed form gets a new one.
    const idempotencyKey = useRef('')

    const messageFor = useCallback(
        (error: unknown) => {
            if (error instanceof NotImplementedError) {
                return t('gym.unavailable')
            }
            if (error instanceof ForbiddenError) {
                return t('gym.points.notAllowed')
            }
            return t('gym.points.loadFailed')
        },
        [t],
    )

    useEffect(() => {
        const term = search.trim()
        setSearchError('')
        if (term.length < 2) {
            setMatches([])
            return
        }
        let cancelled = false
        const timer = setTimeout(() => {
            apiLookupGymMembers(term)
                .then((found) => !cancelled && setMatches(found))
                .catch((error) => {
                    if (cancelled) return
                    setMatches([])
                    setSearchError(messageFor(error))
                })
        }, 400)
        return () => {
            cancelled = true
            clearTimeout(timer)
        }
    }, [search, messageFor])

    const load = useCallback(
        async (userId: string, from?: string) => {
            setLoadError('')
            try {
                const result = await apiGetMemberPoints(userId, from)
                // Another member was picked while this one loaded.
                if (current.current !== userId) return
                setPoints(result)
                setTransactions((all) =>
                    from
                        ? [...all, ...result.transactions.items]
                        : result.transactions.items,
                )
                setCursor(result.transactions.nextCursor)
            } catch (error) {
                if (current.current === userId) setLoadError(messageFor(error))
            }
        },
        [messageFor],
    )

    const selectMember = (picked: MemberLookupDto) => {
        current.current = picked.userId
        idempotencyKey.current = ''
        setMember(picked)
        setPoints(null)
        setTransactions([])
        setCursor(null)
        setAmount('')
        setReason('')
        setFormError('')
        void load(picked.userId)
    }

    const change = (setter: (value: string) => void) => (value: string) => {
        idempotencyKey.current = ''
        setter(value)
    }

    const ask = () => {
        if (!/^-?\d+$/.test(amount) || Number(amount) === 0) {
            return setFormError(t('gym.points.amountRule'))
        }
        if (!reason.trim()) return setFormError(t('gym.points.reasonRequired'))
        setFormError('')
        idempotencyKey.current ||= crypto.randomUUID()
        setConfirmAmount(amount)
        setIsConfirmOpen(true)
    }

    const close = () => {
        if (!inFlight.current) setIsConfirmOpen(false)
    }

    const confirm = async () => {
        if (!member || inFlight.current) return
        inFlight.current = true
        setIsSaving(true)
        try {
            await apiAdjustMemberPoints(
                member.userId,
                { points: Number(amount), reason: reason.trim() },
                idempotencyKey.current,
            )
            toast.push(
                createElement(Notification, {
                    type: 'success',
                    title: t('gym.points.adjusted'),
                }),
                { placement: 'top-center' },
            )
            setIsConfirmOpen(false)
            idempotencyKey.current = ''
            setAmount('')
            setReason('')
            void load(member.userId)
        } catch (error) {
            setIsConfirmOpen(false)
            showApiErrorToast(error, t('gym.points.adjustFailed'))
        } finally {
            inFlight.current = false
            setIsSaving(false)
        }
    }

    return {
        search,
        setSearch,
        matches,
        searchError,
        member,
        selectMember,
        points,
        transactions,
        hasMore: cursor !== null,
        loadMore: () => {
            if (member && cursor) void load(member.userId, cursor)
        },
        loadError,
        amount,
        setAmount: change(setAmount),
        reason,
        setReason: change(setReason),
        formError,
        ask,
        confirmAmount,
        isConfirmOpen,
        isSaving,
        close,
        confirm: () => void confirm(),
    }
}
