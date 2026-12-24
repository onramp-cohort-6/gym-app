import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { StatusFilterProps } from '../../interfaces'

const StatusFilter = ({ value, options, onChange }: StatusFilterProps) => {
    const { t } = useTranslation()

    return (
        <div className="w-44">
            <Select
                size="sm"
                isSearchable={false}
                aria-label={t('gym.escalations.status')}
                options={options}
                value={options.find((option) => option.value === value)}
                onChange={(option) => onChange(option?.value ?? '')}
            />
        </div>
    )
}

export default StatusFilter
