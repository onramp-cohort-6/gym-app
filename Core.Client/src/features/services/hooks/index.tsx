import { useCallback, useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Tag from '@/kit/ui/Tag'
import useListPage from '@/components/ListPage/hooks/useListPage'
import {
    apiCreateService,
    apiGetService,
    apiGetServices,
    apiUpdateService,
} from '@/infrastructure/api/gym/servicesApi'
import { apiGetMyWorkspaces } from '@/infrastructure/api/workspaceApi'
import { useSessionUser } from '@/store/authStore'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    SaveServiceRequest,
    ServiceDto,
    ServiceListItemDto,
} from '@/infrastructure/api/gym/servicesApi'
import type {
    ServiceFilters,
    ServiceFormValues,
    ServiceKindOption,
    ServicesState,
} from '../interfaces'

/** The server's largest cursor page, and a stop so a bad cursor can never loop forever. */
const TAKE = 50
const MAX_CURSOR_PAGES = 40

const INITIAL_FILTERS: ServiceFilters = { kind: '' }

const toRequest = (values: ServiceFormValues): SaveServiceRequest => ({
    name: values.name.trim(),
    kind: values.kind,
    description: values.description.trim() || null,
    durationMinutes: Number(values.durationMinutes),
    defaultCapacity: Number(values.defaultCapacity),
    price: values.price.trim() === '' ? null : Number(values.price),
    requiresCoach: values.requiresCoach,
    requiresApproval: values.requiresApproval,
    isActive: values.isActive,
})

/** `GET /services` is cursor-paged, so the whole (small) list is read and paged here. */
async function readAllServices(kind: ServiceFilters['kind']) {
    const all: ServiceListItemDto[] = []
    let cursor: string | undefined
    for (let i = 0; i < MAX_CURSOR_PAGES; i++) {
        const page = await apiGetServices({
            kind: kind || undefined,
            cursor,
            take: TAKE,
        })
        all.push(...page.items)
        if (!page.nextCursor) break
        cursor = page.nextCursor
    }
    return all
}

/** The session gym's currency, or null. Prices show as plain numbers without it. */
function useGymCurrency() {
    const workspaceId = useSessionUser((s) => s.user.workspaceId)
    const [currency, setCurrency] = useState<string | null>(null)

    useEffect(() => {
        let active = true
        apiGetMyWorkspaces()
            .then((res) => {
                const gym = res.data?.find((w) => w.workspaceId === workspaceId)
                if (active) setCurrency(gym?.currency ?? null)
            })
            .catch(() => undefined)
        return () => {
            active = false
        }
    }, [workspaceId])

    return currency
}

export default function useServices(): ServicesState {
    const { t, i18n } = useTranslation()
    const currency = useGymCurrency()

    const labels = useMemo(
        () => ({
            add: t('gymServices.add'),
            edit: t('gymServices.edit'),
            cancel: t('gymServices.cancel'),
            save: t('gymServices.save'),
            createTitle: t('gymServices.createTitle'),
            editTitle: t('gymServices.editTitle'),
            created: t('gymServices.created'),
            updated: t('gymServices.updated'),
            saveFailed: t('gymServices.saveFailed'),
            loadFailed: t('gymServices.loadFailed'),
            retry: t('gymServices.retry'),
        }),
        [t],
    )

    const state = useListPage<
        ServiceListItemDto,
        ServiceFormValues,
        ServiceFilters
    >({
        getId: (service) => service.id,
        getName: (service) => service.name,
        initialFilters: INITIAL_FILTERS,
        labels,
        fetchPage: async ({ page = 1, pageSize = 20, filters }) => {
            const all = await readAllServices(filters.kind)
            const start = (page - 1) * pageSize
            return {
                items: all.slice(start, start + pageSize),
                page,
                pageSize,
                totalCount: all.length,
                totalPages: Math.ceil(all.length / pageSize),
            }
        },
        create: (values) => apiCreateService(toRequest(values)),
        update: (service, values) =>
            apiUpdateService(service.id, toRequest(values)),
    })

    const editingId = state.drawer.isOpen ? state.drawer.item?.id : undefined
    const [loaded, setLoaded] = useState<ServiceDto | null>(null)
    const [failedId, setFailedId] = useState<string | null>(null)
    const [attempt, setAttempt] = useState(0)

    useEffect(() => {
        setLoaded(null)
        setFailedId(null)
        if (!editingId) return
        // A slow answer for a row that is no longer being edited is dropped.
        let active = true
        apiGetService(editingId)
            .then((service) => {
                if (active) setLoaded(service)
            })
            .catch(() => {
                if (active) setFailedId(editingId)
            })
        return () => {
            active = false
        }
    }, [editingId, attempt])

    const retry = useCallback(() => setAttempt((n) => n + 1), [])
    const service = loaded && loaded.id === editingId ? loaded : null
    const hasFailed = Boolean(editingId) && failedId === editingId

    const columns: ColumnDef<ServiceListItemDto>[] = useMemo(() => {
        const money = new Intl.NumberFormat(
            i18n.language,
            currency
                ? { style: 'currency', currency }
                : { minimumFractionDigits: 2 },
        )
        return [
            {
                id: 'name',
                header: t('gymServices.name'),
                cell: ({ row }) => (
                    <span className="font-medium text-sm">
                        {row.original.name}
                    </span>
                ),
            },
            {
                id: 'kind',
                header: t('gymServices.kind'),
                cell: ({ row }) => t(`gymServices.kinds.${row.original.kind}`),
            },
            {
                id: 'duration',
                header: t('gymServices.duration'),
                cell: ({ row }) =>
                    t('gymServices.minutes', {
                        count: row.original.durationMinutes,
                    }),
            },
            {
                id: 'price',
                header: t('gymServices.price'),
                cell: ({ row }) =>
                    row.original.price === null
                        ? t('gymServices.included')
                        : money.format(row.original.price),
            },
            {
                id: 'approval',
                header: t('gymServices.approval'),
                cell: ({ row }) =>
                    row.original.requiresApproval
                        ? t('gymServices.yes')
                        : t('gymServices.no'),
            },
            {
                id: 'status',
                header: t('gymServices.status'),
                cell: ({ row }) => (
                    <Tag>
                        {row.original.isActive
                            ? t('gymServices.active')
                            : t('gymServices.inactive')}
                    </Tag>
                ),
            },
        ]
    }, [t, i18n.language, currency])

    const kindOptions: ServiceKindOption[] = useMemo(
        () => [
            { value: '', label: t('gymServices.allKinds') },
            { value: 'Class', label: t('gymServices.kinds.Class') },
            { value: 'Personal', label: t('gymServices.kinds.Personal') },
        ],
        [t],
    )

    return {
        state,
        columns,
        detail: {
            service,
            isLoading: Boolean(editingId) && !service && !hasFailed,
            hasFailed,
            retry,
        },
        kindOptions,
    }
}
