import { useTranslation } from 'react-i18next'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import type { ResultsFiltersProps } from '../interfaces'

const DATES = ['from', 'to'] as const

const ResultsFilters = ({
    filters,
    ruleOptions,
    badRange,
    onChange,
}: ResultsFiltersProps) => {
    const { t } = useTranslation()

    return (
        <div className="mb-4 flex flex-wrap items-end gap-3">
            <label className="flex flex-col gap-1 text-sm">
                {t('comeback.cases.rule')}
                <Select
                    className="min-w-48"
                    isSearchable={false}
                    options={ruleOptions}
                    value={ruleOptions.find((o) => o.value === filters.ruleId)}
                    onChange={(o) => onChange({ ruleId: o?.value ?? '' })}
                />
            </label>
            {DATES.map((key) => (
                <label key={key} className="flex flex-col gap-1 text-sm">
                    {t(`comeback.results.${key}`)}
                    <Input
                        type="date"
                        invalid={badRange}
                        value={filters[key]}
                        onChange={(e) => onChange({ [key]: e.target.value })}
                    />
                </label>
            ))}
        </div>
    )
}

export default ResultsFilters
