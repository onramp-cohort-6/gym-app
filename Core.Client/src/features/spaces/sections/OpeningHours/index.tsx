import { Controller, useFieldArray } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { PiPlusDuotone, PiTrashDuotone } from 'react-icons/pi'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { weekDays } from '../../weekDays'
import type { OpeningHoursProps } from '../../interfaces'

const TIMES = [
    { name: 'opensAt', label: 'gymSpaces.opens' },
    { name: 'closesAt', label: 'gymSpaces.closes' },
] as const

const OpeningHours = ({ control, errors }: OpeningHoursProps) => {
    const { t, i18n } = useTranslation()
    const { fields, append, remove } = useFieldArray({
        control,
        name: 'hours',
    })

    return (
        <fieldset className="mb-6">
            <legend className="font-semibold">{t('gymSpaces.hours')}</legend>
            <p className="text-xs mb-3">{t('gymSpaces.hoursHint')}</p>
            {weekDays(i18n.language).map((day) => {
                const rows = fields
                    .map((field, index) => ({ field, index }))
                    .filter(({ field }) => field.dayOfWeek === day.value)
                return (
                    <div key={day.value} className="flex gap-3 mb-2">
                        <span className="min-w-12 pt-2 font-medium">
                            {day.label}
                        </span>
                        <div className="flex-1">
                            {rows.length === 0 && (
                                <span className="inline-block pt-2">
                                    {t('gymSpaces.closed')}
                                </span>
                            )}
                            {rows.map(({ field, index }) => {
                                const row = errors.hours?.[index]
                                const message =
                                    row?.opensAt?.message ??
                                    row?.closesAt?.message
                                return (
                                    <div key={field.id} className="mb-2">
                                        <div className="flex items-center gap-2">
                                            {TIMES.map(({ name, label }) => (
                                                <Controller
                                                    key={name}
                                                    name={`hours.${index}.${name}`}
                                                    control={control}
                                                    render={({ field }) => (
                                                        // A native time input gives the `HH:mm` string itself: no Date, no time zone.
                                                        <Input
                                                            {...field}
                                                            type="time"
                                                            size="sm"
                                                            invalid={Boolean(
                                                                message,
                                                            )}
                                                            aria-label={`${day.label} ${t(label)}`}
                                                        />
                                                    )}
                                                />
                                            ))}
                                            <Button
                                                type="button"
                                                size="sm"
                                                variant="plain"
                                                icon={<PiTrashDuotone />}
                                                aria-label={`${day.label} ${t('gymSpaces.removeHours')}`}
                                                onClick={() => remove(index)}
                                            />
                                        </div>
                                        {message && (
                                            <p className="text-error text-xs mt-1">
                                                {t(message)}
                                            </p>
                                        )}
                                    </div>
                                )
                            })}
                        </div>
                        <Button
                            type="button"
                            size="sm"
                            variant="plain"
                            icon={<PiPlusDuotone />}
                            aria-label={`${day.label} ${t('gymSpaces.addHours')}`}
                            onClick={() =>
                                append({
                                    dayOfWeek: day.value,
                                    opensAt: '',
                                    closesAt: '',
                                })
                            }
                        />
                    </div>
                )
            })}
        </fieldset>
    )
}

export default OpeningHours
