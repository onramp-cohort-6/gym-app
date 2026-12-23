import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { StatusFilterProps } from '../interfaces'

const STATUSES = ['Reserved', 'Collected', 'Cancelled', 'Expired'] as const

const StatusFilter = ({ value, onChange }: StatusFilterProps) => {
    const { t } = useTranslation()
    const options = [
        { value: '' as const, label: t('gym.reservations.all') },
        ...STATUSES.map((status) => ({
            value: status,
            label: t(`gym.reservations.status.${status}`),
        })),
    ]

    return (
        <Select
            className="min-w-48"
            size="sm"
            options={options}
            value={options.find((o) => o.value === value)}
            onChange={(option) => onChange(option?.value ?? '')}
        />
    )
}

export default StatusFilter
