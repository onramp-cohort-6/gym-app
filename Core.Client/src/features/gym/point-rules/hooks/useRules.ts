import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
    apiGetPointRules,
    apiUpdatePointRule,
} from '@/infrastructure/api/gym/pointsApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type { PointRuleDto } from '@/infrastructure/api/gym/pointsApi'
import type { RuleRow, RulesState } from '../interfaces'

const toRow = (rule: PointRuleDto): RuleRow => ({
    ...rule,
    draft: String(rule.points),
    isSaving: false,
})

export default function useRules(
    track: <T>(request: Promise<T>) => Promise<T>,
): RulesState {
    const { t } = useTranslation()
    const [rules, setRules] = useState<RuleRow[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [loadFailed, setLoadFailed] = useState(false)

    useEffect(() => {
        let cancelled = false
        track(apiGetPointRules())
            .then((all) => !cancelled && setRules(all.map(toRow)))
            .catch(() => !cancelled && setLoadFailed(true))
            .finally(() => !cancelled && setIsLoading(false))
        return () => {
            cancelled = true
        }
    }, [track])

    const patch = (code: string, change: Partial<RuleRow>) =>
        setRules((all) =>
            all.map((r) => (r.code === code ? { ...r, ...change } : r)),
        )

    const save = async (code: string, points: number, isEnabled: boolean) => {
        patch(code, { isSaving: true })
        try {
            const saved = await apiUpdatePointRule(code, { points, isEnabled })
            // Only what was saved changes: a half-typed amount survives a switch flip.
            setRules((all) =>
                all.map((r) =>
                    r.code === code
                        ? {
                              ...r,
                              points: saved.points,
                              isEnabled: saved.isEnabled,
                              isSaving: false,
                          }
                        : r,
                ),
            )
        } catch (error) {
            patch(code, { isSaving: false })
            showApiErrorToast(error, t('gym.points.saveFailed'))
        }
    }

    const find = (code: string) => rules.find((r) => r.code === code)

    return {
        rules,
        isLoading,
        loadFailed,
        setDraft: (code, draft) => patch(code, { draft }),
        saveAmount: (code) => {
            const rule = find(code)
            if (!rule || !/^\d+$/.test(rule.draft)) return
            void save(code, Number(rule.draft), rule.isEnabled)
        },
        setEnabled: (code, isEnabled) => {
            const rule = find(code)
            if (rule) void save(code, rule.points, isEnabled)
        },
    }
}
