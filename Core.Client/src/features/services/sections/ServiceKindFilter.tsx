import Select from '@/kit/ui/Select'
import type { ServiceKindFilterProps } from '../interfaces'

const ServiceKindFilter = ({
    value,
    options,
    onChange,
}: ServiceKindFilterProps) => (
    <Select
        className="w-48"
        options={options}
        value={options.find((option) => option.value === value) ?? null}
        onChange={(option) => onChange(option?.value ?? '')}
    />
)

export default ServiceKindFilter
