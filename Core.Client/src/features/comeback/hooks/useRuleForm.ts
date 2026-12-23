import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type {
    RuleFields,
    RuleFormProps,
    RuleFormState,
    RuleNumberField,
} from '../interfaces'

/** The lowest value each number takes; the holdout is also capped at 100. */
const MINIMUMS: Record<RuleNumberField, number> = {
    inactiveDays: 1,
    minStreakWeeks: 1,
    lookbackDays: 1,
    cooldownDays: 0,
    holdoutPercent: 0,
}

const DEFAULTS: RuleFields = {
    name: '',
    inactiveDays: '14',
    minStreakWeeks: '2',
    lookbackDays: '56',
    cooldownDays: '30',
    messageTemplate: '',
    holdoutPercent: '20',
    isEnabled: true,
}

export default function useRuleForm({
    item,
    onSubmit,
}: RuleFormProps): RuleFormState {
    const { t } = useTranslation()
    const [fields, setFields] = useState<RuleFields>(() =>
        item
            ? {
                  name: item.name,
                  inactiveDays: String(item.inactiveDays),
                  minStreakWeeks: String(item.minStreakWeeks),
                  lookbackDays: String(item.lookbackDays),
                  cooldownDays: String(item.cooldownDays),
                  messageTemplate: item.messageTemplate,
                  holdoutPercent: String(item.holdoutPercent),
                  isEnabled: item.isEnabled,
              }
            : DEFAULTS,
    )
    const [errors, setErrors] = useState<RuleFormState['errors']>({})

    const set: RuleFormState['set'] = (key, value) =>
        setFields((current) => ({ ...current, [key]: value }))

    const save = () => {
        const found: RuleFormState['errors'] = {}
        if (!fields.name.trim()) found.name = t('comeback.rules.required')
        if (!fields.messageTemplate.trim()) {
            found.messageTemplate = t('comeback.rules.required')
        }
        for (const key of Object.keys(MINIMUMS) as RuleNumberField[]) {
            const min = MINIMUMS[key]
            const max = key === 'holdoutPercent' ? 100 : Number.MAX_SAFE_INTEGER
            const value = Number(fields[key])
            if (!/^\d+$/.test(fields[key]) || value < min || value > max) {
                found[key] =
                    key === 'holdoutPercent'
                        ? t('comeback.rules.percent')
                        : t('comeback.rules.wholeNumber', { min })
            }
        }
        setErrors(found)
        if (Object.keys(found).length > 0) return

        void onSubmit({
            name: fields.name.trim(),
            inactiveDays: Number(fields.inactiveDays),
            minStreakWeeks: Number(fields.minStreakWeeks),
            lookbackDays: Number(fields.lookbackDays),
            cooldownDays: Number(fields.cooldownDays),
            messageTemplate: fields.messageTemplate.trim(),
            holdoutPercent: Number(fields.holdoutPercent),
            isEnabled: fields.isEnabled,
        })
    }

    return { fields, errors, set, save }
}
