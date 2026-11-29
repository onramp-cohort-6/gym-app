import Input from '@/kit/ui/Input'
import { FormItem } from '@/kit/ui/Form'
import { LIMIT_FIELDS, digitsOnly } from './integrationSettings'
import type { IntegrationSettingsField } from '@/domain/interfaces/IAccountSettings'

export interface IntegrationLimitsFieldsProps {
    /** The schema fields that are rate limits (already filtered). */
    fields: IntegrationSettingsField[]
    values: Record<string, string>
    onChange: (key: string, value: string) => void
}

/**
 * The "Limits" block of an integration: how often the same person can be messaged. Empty means
 * "use the default", which is shown as the placeholder. Saved with the rest of the settings.
 */
const IntegrationLimitsFields = ({
    fields,
    values,
    onChange,
}: IntegrationLimitsFieldsProps) => {
    if (fields.length === 0) return null

    return (
        <div className="mt-2 pt-4 border-t border-gray-200 dark:border-gray-600">
            <p className="text-sm font-semibold">Limits</p>
            <p className="text-xs text-gray-400 mb-3">
                Stop the same person from being messaged too often. Leave a box
                empty to use the default shown in it.
            </p>
            <div className="flex flex-col gap-4">
                {fields.map((field) => {
                    const meta = LIMIT_FIELDS[field.key]
                    return (
                        <FormItem key={field.key} label={meta.label}>
                            <Input
                                inputMode="numeric"
                                placeholder={`Default: ${meta.defaultValue}`}
                                suffix={
                                    <span className="text-xs text-gray-400">
                                        {meta.unit}
                                    </span>
                                }
                                value={values[field.key] ?? ''}
                                onChange={(e) =>
                                    onChange(
                                        field.key,
                                        digitsOnly(e.target.value),
                                    )
                                }
                            />
                            <p className="text-xs text-gray-400 mt-1">
                                {meta.help}
                            </p>
                        </FormItem>
                    )
                })}
            </div>
        </div>
    )
}

export default IntegrationLimitsFields
