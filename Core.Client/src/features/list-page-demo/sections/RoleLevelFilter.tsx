import Select from '@/kit/ui/Select'
import type { RoleLevelFilterProps } from '../interfaces'

const RoleLevelFilter = ({
    value,
    options,
    onChange,
}: RoleLevelFilterProps) => (
    <div className="w-48">
        <Select
            size="sm"
            isSearchable={false}
            options={options}
            value={options.find((option) => option.value === value)}
            onChange={(option) => onChange(option?.value ?? '')}
        />
    </div>
)

export default RoleLevelFilter
