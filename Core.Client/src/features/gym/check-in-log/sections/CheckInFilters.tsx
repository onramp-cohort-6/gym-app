import { useTranslation } from 'react-i18next'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import type { CheckInLogFiltersProps } from '../interfaces'

const CheckInFilters = ({ filters, onChange }: CheckInLogFiltersProps) => {
    const { t } = useTranslation()

    const methods = [
        { value: '', label: t('gym.checkInLog.allMethods') },
        { value: 'Qr', label: t('gym.checkInLog.methods.Qr') },
        {
            value: 'StaffCorrection',
            label: t('gym.checkInLog.methods.StaffCorrection'),
        },
    ] as const
    const statuses = [
        { value: '', label: t('gym.checkInLog.allStatuses') },
        { value: 'Accepted', label: t('gym.checkInLog.statuses.Accepted') },
        { value: 'Refused', label: t('gym.checkInLog.statuses.Refused') },
    ] as const

    return (
        <>
            <label className="flex items-center gap-2 text-sm">
                {t('gym.checkInLog.from')}
                <Input
                    size="sm"
                    type="date"
                    value={filters.from}
                    max={filters.to || undefined}
                    onChange={(event) => onChange({ from: event.target.value })}
                />
            </label>
            <label className="flex items-center gap-2 text-sm">
                {t('gym.checkInLog.to')}
                <Input
                    size="sm"
                    type="date"
                    value={filters.to}
                    min={filters.from || undefined}
                    onChange={(event) => onChange({ to: event.target.value })}
                />
            </label>
            <div className="w-44">
                <Select
                    size="sm"
                    isSearchable={false}
                    options={methods}
                    value={methods.find((o) => o.value === filters.method)}
                    onChange={(option) =>
                        onChange({ method: option?.value ?? '' })
                    }
                />
            </div>
            <div className="w-40">
                <Select
                    size="sm"
                    isSearchable={false}
                    options={statuses}
                    value={statuses.find((o) => o.value === filters.status)}
                    onChange={(option) =>
                        onChange({ status: option?.value ?? '' })
                    }
                />
            </div>
        </>
    )
}

export default CheckInFilters
