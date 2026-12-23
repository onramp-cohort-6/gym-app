import Select from '@/kit/ui/Select'
import type { ReportCaseFiltersProps } from '../interfaces'

const ReportCaseFilters = ({
    filters,
    statusOptions,
    typeOptions,
    onChange,
}: ReportCaseFiltersProps) => (
    <>
        <Select
            className="w-48"
            options={statusOptions}
            value={
                statusOptions.find((o) => o.value === filters.status) ?? null
            }
            onChange={(option) => onChange({ status: option?.value ?? '' })}
        />
        <Select
            className="w-48"
            options={typeOptions}
            value={
                typeOptions.find((o) => o.value === filters.targetType) ?? null
            }
            onChange={(option) => onChange({ targetType: option?.value ?? '' })}
        />
    </>
)

export default ReportCaseFilters
