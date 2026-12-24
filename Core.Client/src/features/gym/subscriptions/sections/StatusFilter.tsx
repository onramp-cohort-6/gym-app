import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { StatusFilterProps } from '../interfaces'

const STATUSES = ['Active', 'Frozen', 'Expired', 'Cancelled'] as const

const StatusFilter = ({ value, onChange }: StatusFilterProps) => {
    const { t } = useTranslation()
    const options = [
        { value: '' as const, label: t('gym.subscriptions.all') },
        ...STATUSES.map((status) => ({
            value: status,
            label: t(`gym.members.subscriptionStatus.${status}`),
        })),
    ]

    return (
        <Select
            className="min-w-48"
            size="sm"
            isSearchable={false}
            aria-label={t('gym.subscriptions.status')}
            options={options}
            value={options.find((o) => o.value === value)}
            onChange={(option) => onChange(option?.value ?? '')}
        />
    )
}

export default StatusFilter
