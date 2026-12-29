import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { JoinRequestStatus, StatusFilterProps } from '../interfaces'

const STATUSES: JoinRequestStatus[] = ['Pending', 'Rejected', 'Blocked']

const StatusFilter = ({ value, onChange }: StatusFilterProps) => {
    const { t } = useTranslation()
    const options = STATUSES.map((status) => ({
        value: status,
        label:
            status === 'Blocked'
                ? t('gym.joinRequests.blocked')
                : t(`gym.members.status.${status}`),
    }))

    return (
        <div className="w-52">
            <Select
                size="sm"
                isSearchable={false}
                aria-label={t('gym.joinRequests.statusFilter')}
                options={options}
                value={options.find((option) => option.value === value)}
                onChange={(option) => option && onChange(option.value)}
            />
        </div>
    )
}

export default StatusFilter
