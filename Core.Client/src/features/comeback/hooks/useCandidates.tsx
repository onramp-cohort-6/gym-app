import { createElement, useCallback, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import usePagedList from '@/hooks/usePagedList'
import Avatar from '@/kit/ui/Avatar'
import Notification from '@/kit/ui/Notification'
import Tag from '@/kit/ui/Tag'
import toast from '@/kit/ui/toast'
import { ApiError } from '@/core'
import {
    apiApproveComebackCases,
    apiGetComebackCases,
    apiRejectComebackCases,
    COMEBACK_APPROVE_LIMIT,
} from '@/infrastructure/api/gym/comebackApi'
import { parseGymDate, parseTimestamp } from '@/infrastructure/api/gym/dates'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { translateComebackError } from '../errors'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    ComebackCaseDto,
    ComebackCaseStatus,
    ComebackRuleDto,
} from '@/infrastructure/api/gym/comebackApi'
import type {
    CandidateDecision,
    CandidateFilters,
    CandidatesState,
} from '../interfaces'

const INITIAL_FILTERS: CandidateFilters = {
    status: 'PendingApproval',
    ruleId: '',
}
const DEFAULT_HOLDOUT = 20
const STATUSES: ComebackCaseStatus[] = [
    'PendingApproval',
    'Approved',
    'Rejected',
    'Sent',
    'Tracking',
    'Returned',
    'NotReturned',
]
/** These codes mean the page is out of date, so the selection is dropped and the list is read again. */
const STALE_CODES = ['ComebackCase.NotFound', 'Comeback.CaseNotPending']

const pushToast = (title: string, type: 'success' | 'warning') =>
    toast.push(createElement(Notification, { title, type }), {
        placement: 'top-center',
    })

export default function useCandidates(
    track: <T>(request: Promise<T>) => Promise<T>,
    rules: ComebackRuleDto[],
): CandidatesState {
    const { t, i18n } = useTranslation()
    const [filters, setFiltersState] = useState(INITIAL_FILTERS)
    const [pageSize, setPageSizeState] = useState(20)
    // Case id to rule name: the selection outlives the page it was made on.
    const [selection, setSelection] = useState(new Map<string, string>())
    const [decision, setDecision] = useState<CandidateDecision>(null)
    const [message, setMessage] = useState('')
    const [isSaving, setIsSaving] = useState(false)
    const saving = useRef(false)

    const list = usePagedList<ComebackCaseDto>({
        enabled: true,
        pageSize,
        filterKey: JSON.stringify(filters),
        fetchPage: ({ page, pageSize: size }) =>
            track(
                apiGetComebackCases({
                    page,
                    pageSize: size,
                    status: filters.status || undefined,
                    ruleId: filters.ruleId || undefined,
                }),
            ),
    })
    const { reload, setPage } = list

    const clearSelection = useCallback(() => setSelection(new Map()), [])

    const setFilters = useCallback(
        (patch: Partial<CandidateFilters>) => {
            setFiltersState((current) => ({ ...current, ...patch }))
            clearSelection()
        },
        [clearSelection],
    )

    const setPageSize = useCallback(
        (size: number) => {
            setPageSizeState(size)
            setPage(1)
        },
        [setPage],
    )

    const isSelected = useCallback(
        (row: ComebackCaseDto) => selection.has(row.id),
        [selection],
    )

    const select = (checked: boolean, rows: ComebackCaseDto[]) => {
        const next = new Map(selection)
        let skipped = false
        for (const row of rows) {
            if (!checked) next.delete(row.id)
            else if (next.size < COMEBACK_APPROVE_LIMIT || next.has(row.id)) {
                next.set(row.id, row.ruleName)
            } else skipped = true
        }
        setSelection(next)
        if (skipped) {
            pushToast(
                t('comeback.cases.limit', { max: COMEBACK_APPROVE_LIMIT }),
                'warning',
            )
        }
    }

    const holdoutPercent = useMemo(() => {
        const percents = [...selection.values()].map(
            (name) =>
                rules.find((rule) => rule.name === name)?.holdoutPercent ??
                DEFAULT_HOLDOUT,
        )
        if (percents.length === 0) return String(DEFAULT_HOLDOUT)
        const low = Math.min(...percents)
        const high = Math.max(...percents)
        return low === high ? String(low) : `${low}-${high}`
    }, [selection, rules])

    const ask = useCallback((next: CandidateDecision) => {
        if (saving.current) return
        setDecision(next)
        setMessage('')
    }, [])

    const confirm = async () => {
        if (!decision || saving.current) return
        saving.current = true
        setIsSaving(true)
        const ids = [...selection.keys()]
        try {
            if (decision === 'approve') {
                const result = await apiApproveComebackCases(
                    ids,
                    message.trim() || null,
                )
                pushToast(
                    t('comeback.cases.approved', { ...result }),
                    'success',
                )
            } else {
                const { rejected } = await apiRejectComebackCases(ids)
                pushToast(t('comeback.cases.rejected', { rejected }), 'success')
            }
            setDecision(null)
            clearSelection()
            reload()
        } catch (error) {
            showApiErrorToast(
                translateComebackError(error, t),
                t('comeback.cases.saveFailed'),
            )
            if (
                error instanceof ApiError &&
                STALE_CODES.includes(error.code ?? '')
            ) {
                setDecision(null)
                clearSelection()
                reload()
            }
        } finally {
            saving.current = false
            setIsSaving(false)
        }
    }

    const selectable = filters.status === 'PendingApproval'

    const columns: ColumnDef<ComebackCaseDto>[] = useMemo(() => {
        const times = new Intl.DateTimeFormat(i18n.language, {
            dateStyle: 'medium',
            timeStyle: 'short',
        })
        // A gym-local date has no time zone: format it as UTC so the day never shifts.
        const days = new Intl.DateTimeFormat(i18n.language, {
            dateStyle: 'medium',
            timeZone: 'UTC',
        })
        const day = (value: string) => {
            const { year, month, day: date } = parseGymDate(value)
            return days.format(Date.UTC(year, month - 1, date))
        }
        const base: ColumnDef<ComebackCaseDto>[] = [
            {
                id: 'member',
                header: t('comeback.cases.member'),
                cell: ({ row }) => (
                    <div className="flex items-center gap-2">
                        <Avatar
                            size={28}
                            src={row.original.member.avatarUrl ?? undefined}
                        />
                        <span className="font-medium" dir="auto">
                            {row.original.member.displayName}
                        </span>
                    </div>
                ),
            },
            {
                id: 'rule',
                header: t('comeback.cases.rule'),
                cell: ({ row }) => (
                    <span dir="auto">{row.original.ruleName}</span>
                ),
            },
            {
                id: 'lastCheckIn',
                header: t('comeback.cases.lastCheckIn'),
                cell: ({ row }) => day(row.original.lastCheckInDate),
            },
            {
                id: 'daysInactive',
                header: t('comeback.cases.daysInactive'),
                cell: ({ row }) => row.original.daysInactive,
            },
            {
                id: 'detected',
                header: t('comeback.cases.detected'),
                cell: ({ row }) =>
                    times.format(parseTimestamp(row.original.detectedAt)),
            },
            {
                id: 'status',
                header: t('comeback.status'),
                cell: ({ row }) => (
                    <Tag>{t(`comeback.statuses.${row.original.status}`)}</Tag>
                ),
            },
        ]
        if (selectable) return base
        return [
            ...base,
            {
                id: 'group',
                header: t('comeback.cases.group'),
                cell: ({ row }) =>
                    row.original.studyGroup
                        ? t(`comeback.groups.${row.original.studyGroup}`)
                        : '—',
            },
            {
                id: 'approvedBy',
                header: t('comeback.cases.approvedBy'),
                cell: ({ row }) => (
                    <div>
                        <div dir="auto">
                            {row.original.approvedByName ?? '—'}
                        </div>
                        {row.original.approvedAt && (
                            <div className="text-xs">
                                {times.format(
                                    parseTimestamp(row.original.approvedAt),
                                )}
                            </div>
                        )}
                    </div>
                ),
            },
            {
                id: 'trackingEnds',
                header: t('comeback.cases.trackingEnds'),
                cell: ({ row }) =>
                    row.original.trackingEndsAt
                        ? times.format(
                              parseTimestamp(row.original.trackingEndsAt),
                          )
                        : '—',
            },
            {
                id: 'returned',
                header: t('comeback.cases.returned'),
                cell: ({ row }) =>
                    t(row.original.returned ? 'comeback.yes' : 'comeback.no'),
            },
        ]
    }, [t, i18n.language, selectable])

    const statusOptions = useMemo(
        () => [
            { value: '', label: t('comeback.cases.allStatuses') },
            ...STATUSES.map((value) => ({
                value,
                label: t(`comeback.statuses.${value}`),
            })),
        ],
        [t],
    )
    const ruleOptions = useMemo(
        () => [
            { value: '', label: t('comeback.cases.allRules') },
            ...rules.map((rule) => ({ value: rule.id, label: rule.name })),
        ],
        [t, rules],
    )

    return {
        list,
        columns,
        filters,
        statusOptions,
        ruleOptions,
        setFilters,
        setPageSize,
        selectable,
        selectedCount: selection.size,
        isSelected,
        select,
        clearSelection,
        decision,
        ask,
        holdoutPercent,
        message,
        setMessage,
        isSaving,
        confirm: () => void confirm(),
    }
}
