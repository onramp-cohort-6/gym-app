import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import DatePicker from '@/kit/ui/DatePicker'
import Select from '@/kit/ui/Select'
import type { BookingFiltersProps } from '../interfaces'

const STATUSES = [
    'Requested',
    'CancelRequested',
    'Approved',
    'Attended',
    'NoShow',
    'Rejected',
    'Withdrawn',
    'Cancelled',
] as const

const BookingFilters = ({
    filters,
    services,
    onChange,
    onClearLinked,
}: BookingFiltersProps) => {
    const { t } = useTranslation()
    const statusOptions = [
        { value: '' as const, label: t('gym.bookings.allStatuses') },
        ...STATUSES.map((status) => ({
            value: status,
            label: t(`gym.bookings.status.${status}`),
        })),
    ]
    const serviceOptions = [
        { value: '', label: t('gym.bookings.allServices') },
        ...services.map(({ id, name }) => ({ value: id, label: name })),
    ]

    return (
        <>
            <Select
                className="min-w-48"
                size="sm"
                options={statusOptions}
                value={statusOptions.find((o) => o.value === filters.status)}
                onChange={(option) => onChange({ status: option?.value ?? '' })}
            />
            <Select
                className="min-w-48"
                size="sm"
                options={serviceOptions}
                value={serviceOptions.find(
                    (o) => o.value === filters.serviceId,
                )}
                onChange={(option) =>
                    onChange({ serviceId: option?.value ?? '' })
                }
            />
            <DatePicker
                clearable
                size="sm"
                className="w-40"
                placeholder={t('gym.bookings.from')}
                value={filters.from}
                onChange={(from) => onChange({ from })}
            />
            <DatePicker
                clearable
                size="sm"
                className="w-40"
                placeholder={t('gym.bookings.to')}
                value={filters.to}
                onChange={(to) => onChange({ to })}
            />
            {filters.sessionId && (
                <Button size="sm" onClick={() => onClearLinked('sessionId')}>
                    {t('gym.bookings.oneSession')} ✕
                </Button>
            )}
            {filters.userId && (
                <Button size="sm" onClick={() => onClearLinked('userId')}>
                    {t('gym.bookings.oneMember')} ✕
                </Button>
            )}
        </>
    )
}

export default BookingFilters
