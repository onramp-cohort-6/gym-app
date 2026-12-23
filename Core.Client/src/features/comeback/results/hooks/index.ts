import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import useUnavailable from '@/features/gym/shared/useUnavailable'
import {
    apiGetComebackResults,
    apiGetComebackRules,
} from '@/infrastructure/api/gym/comebackApi'
import { formatGymDate } from '@/infrastructure/api/gym/dates'
import type {
    ComebackResultsDto,
    ComebackRuleDto,
} from '@/infrastructure/api/gym/comebackApi'
import type { ResultsFilters, ResultsState } from '../interfaces'

const INITIAL_FILTERS: ResultsFilters = { ruleId: '', from: '', to: '' }

/** `2026-12-23` from a date input as the `ddMMyyyy` the API takes. */
const toGymDate = (value: string): string | undefined => {
    if (!value) return undefined
    const [year, month, day] = value.split('-').map(Number)
    return formatGymDate({ year, month, day })
}

export default function useComebackResults(): ResultsState {
    const { t } = useTranslation()
    const { unavailable, track } = useUnavailable()
    const [filters, setFiltersState] = useState(INITIAL_FILTERS)
    const [rules, setRules] = useState<ComebackRuleDto[]>([])
    const [results, setResults] = useState<ComebackResultsDto | null>(null)
    const [isLoading, setIsLoading] = useState(true)
    const [hasFailed, setHasFailed] = useState(false)
    const [attempt, setAttempt] = useState(0)

    const { ruleId, from, to } = filters
    const badRange = Boolean(from && to && to < from)

    useEffect(() => {
        let cancelled = false
        // A failure leaves the rule filter with "all rules" only; the results report their own problem.
        apiGetComebackRules()
            .then((all) => !cancelled && setRules(all))
            .catch(() => undefined)
        return () => {
            cancelled = true
        }
    }, [])

    useEffect(() => {
        if (badRange) return
        let cancelled = false
        setIsLoading(true)
        setHasFailed(false)
        track(
            apiGetComebackResults({
                ruleId: ruleId || undefined,
                from: toGymDate(from),
                to: toGymDate(to),
            }),
        )
            .then((next) => !cancelled && setResults(next))
            .catch(() => !cancelled && setHasFailed(true))
            .finally(() => !cancelled && setIsLoading(false))
        return () => {
            cancelled = true
        }
    }, [ruleId, from, to, badRange, attempt, track])

    const ruleOptions = useMemo(
        () => [
            { value: '', label: t('comeback.cases.allRules') },
            ...rules.map((rule) => ({ value: rule.id, label: rule.name })),
        ],
        [t, rules],
    )

    return {
        filters,
        setFilters: (patch) =>
            setFiltersState((current) => ({ ...current, ...patch })),
        ruleOptions,
        badRange,
        results,
        isLoading,
        hasFailed,
        retry: () => setAttempt((current) => current + 1),
        unavailable,
    }
}
