import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { StatusFilterProps } from '../interfaces'

const StatusFilter = ({ value, onChange }: StatusFilterProps) => {
    const { t } = useTranslation()
    const options = [
        { value: '' as const, label: t('gym.challenges.allStatuses') },
        ...(['Draft', 'Active', 'Ended'] as const).map((status) => ({
            value: status,
            label: t(`gym.challenges.statuses.${status}`),
        })),
    ]

    return (
        <div className="w-44">
            <Select
                size="sm"
                isSearchable={false}
                aria-label={t('gym.challenges.status')}
                options={options}
                value={options.find((option) => option.value === value)}
                onChange={(option) => onChange(option?.value ?? '')}
            />
        </div>
    )
}

export default StatusFilter
