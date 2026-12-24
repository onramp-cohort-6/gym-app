import {
    createElement,
    useCallback,
    useEffect,
    useMemo,
    useRef,
    useState,
} from 'react'
import { useTranslation } from 'react-i18next'
import { ConflictError, ForbiddenError, NotFoundError } from '@/core'
import useListPage from '@/components/ListPage/hooks/useListPage'
import { inputDate } from '@/features/gym/check-in-log/dates'
import { showGymDate, showMoney } from '@/features/gym/members/format'
import useGymCurrency from '@/features/gym/shared/useGymCurrency'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import { Notification, toast } from '@/kit/ui'
import Button from '@/kit/ui/Button'
import { apiLookupGymMembers } from '@/infrastructure/api/gym/gymAdminApi'
import {
    apiAssignSubscription,
    apiCancelSubscription,
    apiFreezeSubscription,
    apiGetMembershipPlans,
    apiGetSubscriptions,
    apiRenewSubscription,
    apiUnfreezeSubscription,
} from '@/infrastructure/api/gym/membershipApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import StatusTag from '../sections/StatusTag'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    CreateSubscriptionRequest,
    MembershipPlanDto,
    SubscriptionDto,
    SubscriptionStatus,
} from '@/infrastructure/api/gym/membershipApi'
import type {
    PendingSubscriptionAction,
    SubscriptionActionKind,
    SubscriptionFilters,
    SubscriptionsState,
} from '../interfaces'

const INITIAL_FILTERS: SubscriptionFilters = { status: '' }

const ACTIONS: Record<SubscriptionStatus, SubscriptionActionKind[]> = {
    Active: ['renew', 'freeze', 'cancel'],
    Frozen: ['unfreeze', 'cancel'],
    Expired: ['renew'],
    Cancelled: [],
}

const CALLS: Record<SubscriptionActionKind, (id: string) => Promise<unknown>> =
    {
        freeze: apiFreezeSubscription,
        unfreeze: apiUnfreezeSubscription,
        cancel: apiCancelSubscription,
        renew: apiRenewSubscription,
    }

export default function useSubscriptions(): SubscriptionsState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const currency = useGymCurrency()
    const [plans, setPlans] = useState<MembershipPlanDto[]>([])
    const [plansFailed, setPlansFailed] = useState(false)
    const [lookupError, setLookupError] = useState('')
    const [pending, setPending] = useState<PendingSubscriptionAction | null>(
        null,
    )
    const [isConfirmOpen, setIsConfirmOpen] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const inFlight = useRef(false)

    const labels = useMemo(
        () => ({
            add: t('gym.subscriptions.assign'),
            createTitle: t('gym.subscriptions.assign'),
            created: t('gym.subscriptions.assigned'),
            saveFailed: t('gym.subscriptions.assignFailed'),
            loadFailed: t('gym.subscriptions.loadFailed'),
            retry: t('gym.subscriptions.retry'),
        }),
        [t],
    )

    const state = useListPage<
        SubscriptionDto,
        CreateSubscriptionRequest,
        SubscriptionFilters
    >({
        getId: (subscription) => subscription.id,
        getName: (subscription) => subscription.member.displayName,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: ({ page, pageSize, filters }) =>
            track(
                apiGetSubscriptions({
                    page,
                    pageSize,
                    status: filters.status || undefined,
                }),
            ),
        create: apiAssignSubscription,
    })
    const { reload } = state.list
    const isFormOpen = state.drawer.isOpen

    // Read again each time the form opens, so a plan archived meanwhile is not offered.
    useEffect(() => {
        if (!isFormOpen) return
        let ignore = false
        setLookupError('')
        setPlansFailed(false)
        apiGetMembershipPlans()
            .then((all) => {
                if (!ignore) setPlans(all.filter((plan) => plan.isActive))
            })
            .catch(() => {
                if (!ignore) setPlansFailed(true)
            })
        return () => {
            ignore = true
        }
    }, [isFormOpen])

    const loadMembers = useCallback(
        async (search: string) => {
            setLookupError('')
            // The lookup needs two characters.
            if (search.trim().length < 2) return []
            try {
                const members = await apiLookupGymMembers(search.trim())
                return members.map((member) => ({
                    value: member.userId,
                    label: member.memberNumber
                        ? `${member.displayName} (${member.memberNumber})`
                        : member.displayName,
                }))
            } catch (error) {
                setLookupError(
                    t(
                        error instanceof ForbiddenError
                            ? 'gym.subscriptions.lookupNotAllowed'
                            : 'gym.subscriptions.lookupFailed',
                    ),
                )
                return []
            }
        },
        [t],
    )

    const rowActions = useCallback(
        (subscription: SubscriptionDto) =>
            ACTIONS[subscription.status].map((kind) => (
                <Button
                    key={kind}
                    size="sm"
                    onClick={() => {
                        setPending({ kind, subscription })
                        setIsConfirmOpen(true)
                    }}
                >
                    {t(`gym.subscriptions.${kind}.action`)}
                </Button>
            )),
        [t],
    )

    const close = useCallback(() => {
        if (!inFlight.current) setIsConfirmOpen(false)
    }, [])

    const confirm = useCallback(async () => {
        if (!pending || inFlight.current) return
        inFlight.current = true
        setIsSaving(true)
        try {
            await CALLS[pending.kind](pending.subscription.id)
            toast.push(
                createElement(Notification, {
                    type: 'success',
                    title: t(`gym.subscriptions.${pending.kind}.done`),
                }),
                { placement: 'top-center' },
            )
            setIsConfirmOpen(false)
            reload()
        } catch (error) {
            if (
                error instanceof ConflictError ||
                error instanceof NotFoundError
            ) {
                // Someone else changed it first: show the list as it is now.
                toast.push(
                    createElement(Notification, {
                        type: 'warning',
                        title: t('gym.subscriptions.changed'),
                    }),
                    { placement: 'top-center' },
                )
                setIsConfirmOpen(false)
                reload()
            } else {
                showApiErrorToast(error, t('gym.subscriptions.actionFailed'))
            }
        } finally {
            inFlight.current = false
            setIsSaving(false)
        }
    }, [pending, reload, t])

    const columns: ColumnDef<SubscriptionDto>[] = useMemo(
        () => [
            {
                id: 'member',
                header: t('gym.subscriptions.member'),
                cell: ({ row }) => (
                    <span className="font-medium">
                        {row.original.member.displayName}
                    </span>
                ),
            },
            {
                id: 'plan',
                header: t('gym.subscriptions.plan'),
                cell: ({ row }) => row.original.planName,
            },
            {
                id: 'dates',
                header: t('gym.subscriptions.dates'),
                cell: ({ row }) => (
                    <div className="whitespace-nowrap">
                        <div>{showGymDate(row.original.startsOn)}</div>
                        <div>
                            {t('gym.subscriptions.until', {
                                date: showGymDate(row.original.expiresOn),
                            })}
                        </div>
                    </div>
                ),
            },
            {
                id: 'price',
                header: t('gym.subscriptions.price'),
                cell: ({ row }) => {
                    const { priceAtPurchase, discountAmount } = row.original
                    return (
                        <div>
                            <div dir="ltr" className="text-start">
                                {showMoney(priceAtPurchase, currency)}
                            </div>
                            {Boolean(discountAmount) && (
                                <div className="text-xs">
                                    {t('gym.subscriptions.discounted', {
                                        amount: showMoney(
                                            discountAmount ?? 0,
                                            currency,
                                        ),
                                    })}
                                </div>
                            )}
                        </div>
                    )
                },
            },
            {
                id: 'status',
                header: t('gym.subscriptions.status'),
                cell: ({ row }) => <StatusTag status={row.original.status} />,
            },
        ],
        [t, currency],
    )

    return {
        state,
        columns,
        rowActions,
        confirmation: {
            pending,
            isOpen: isConfirmOpen,
            isSaving,
            close,
            confirm: () => void confirm(),
        },
        form: {
            plans,
            plansFailed,
            loadMembers,
            lookupError,
            today: inputDate(),
            currency,
        },
        unavailable,
    }
}
