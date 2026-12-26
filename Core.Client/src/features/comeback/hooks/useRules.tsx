import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import useListPage from '@/components/ListPage/hooks/useListPage'
import Tag from '@/kit/ui/Tag'
import { ApiError } from '@/core'
import {
    apiCreateComebackRule,
    apiGetComebackRules,
    apiUpdateComebackRule,
} from '@/infrastructure/api/gym/comebackApi'
import { translateComebackError } from '../errors'
import type { ColumnDef } from '@tanstack/react-table'
import type {
    ComebackRuleDto,
    SaveComebackRuleRequest,
} from '@/infrastructure/api/gym/comebackApi'
import type { RulesState } from '../interfaces'

/** The server returns every rule at once, so one page holds them all. */
const ALL_RULES = 100

export default function useRules(
    track: <T>(request: Promise<T>) => Promise<T>,
): RulesState {
    const { t } = useTranslation()

    const labels = useMemo(
        () => ({
            add: t('comeback.rules.add'),
            edit: t('comeback.rules.edit'),
            createTitle: t('comeback.rules.add'),
            editTitle: t('comeback.rules.edit'),
            created: t('comeback.rules.created'),
            updated: t('comeback.rules.updated'),
            saveFailed: t('comeback.rules.saveFailed'),
            loadFailed: t('comeback.rules.loadFailed'),
            retry: t('comeback.retry'),
        }),
        [t],
    )

    // `state` is read only when a save fails, long after it exists.
    const fail = (error: unknown): never => {
        if (
            error instanceof ApiError &&
            error.code === 'Comeback.RuleNotFound'
        ) {
            state.list.reload()
        }
        throw translateComebackError(error, t)
    }

    const state = useListPage<ComebackRuleDto, SaveComebackRuleRequest>({
        getId: (rule) => rule.id,
        getName: (rule) => rule.name,
        labels,
        pageSize: ALL_RULES,
        fetchPage: async () => {
            const items = await track(apiGetComebackRules())
            return {
                items,
                page: 1,
                pageSize: ALL_RULES,
                totalCount: items.length,
                totalPages: 1,
            }
        },
        create: (values) => apiCreateComebackRule(values).catch(fail),
        update: (rule, values) =>
            apiUpdateComebackRule(rule.id, values).catch(fail),
    })

    const columns: ColumnDef<ComebackRuleDto>[] = useMemo(
        () => [
            {
                id: 'name',
                header: t('comeback.rules.name'),
                cell: ({ row }) => (
                    <span className="font-medium" dir="auto">
                        {row.original.name}
                    </span>
                ),
            },
            {
                id: 'inactiveDays',
                header: t('comeback.rules.inactiveDays'),
                cell: ({ row }) => row.original.inactiveDays,
            },
            {
                id: 'minStreakWeeks',
                header: t('comeback.rules.minStreakWeeks'),
                cell: ({ row }) => row.original.minStreakWeeks,
            },
            {
                id: 'holdout',
                header: t('comeback.rules.holdoutPercent'),
                cell: ({ row }) => `${row.original.holdoutPercent}%`,
            },
            {
                id: 'status',
                header: t('comeback.status'),
                cell: ({ row }) => (
                    <Tag>
                        {t(
                            row.original.isEnabled
                                ? 'comeback.rules.on'
                                : 'comeback.rules.off',
                        )}
                    </Tag>
                ),
            },
        ],
        [t],
    )

    return { state, columns }
}
