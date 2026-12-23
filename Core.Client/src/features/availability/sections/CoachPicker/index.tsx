import { useTranslation } from 'react-i18next'
import Select from '@/kit/ui/Select'
import type { CoachPickerProps } from '../../interfaces'

const CoachPicker = ({
    coaches,
    value,
    loading,
    disabled,
    onChange,
}: CoachPickerProps) => {
    const { t } = useTranslation()
    const options = coaches.map((coach) => ({
        value: coach.userId,
        label: coach.displayName,
    }))

    return (
        <div className="w-64">
            <Select
                aria-label={t('availability.coach')}
                placeholder={t('availability.coach')}
                isLoading={loading}
                isDisabled={disabled}
                options={options}
                value={options.find((option) => option.value === value) ?? null}
                onChange={(option) => option && onChange(option.value)}
            />
        </div>
    )
}

export default CoachPicker
