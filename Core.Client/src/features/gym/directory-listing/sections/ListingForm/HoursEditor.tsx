import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import dayjs from 'dayjs'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { MAX_RANGES_PER_DAY, WEEK } from '../../hooks/schema'
import type { HoursEditorProps, OpeningRange } from '../../interfaces'

const NEW_RANGE: OpeningRange = { opensAt: '06:00', closesAt: '22:00' }
const TIMES = ['opensAt', 'closesAt'] as const

/** The gym's weekly opening hours, up to three ranges a day. */
const HoursEditor = ({ form }: HoursEditorProps) => {
    const { t } = useTranslation()

    return (
        <div className="flex flex-col gap-3">
            {WEEK.map((key, day) => {
                const dayName = dayjs().day(day).format('dddd')
                const error = form.formState.errors.days?.[day]?.message

                return (
                    <Controller
                        key={key}
                        name={`days.${day}`}
                        control={form.control}
                        render={({ field }) => (
                            <fieldset className="flex flex-wrap items-start gap-2 border-b border-gray-200 pb-3 last:border-0 dark:border-gray-700">
                                <legend className="sr-only">{dayName}</legend>
                                <span className="w-24 pt-2 font-semibold">
                                    {dayName}
                                </span>
                                <div className="flex flex-1 flex-col gap-2">
                                    {field.value.length === 0 && (
                                        <span className="pt-2 text-gray-500 dark:text-gray-400">
                                            {t('gym.listing.closed')}
                                        </span>
                                    )}
                                    {field.value.map((range, index) => (
                                        <div
                                            key={index}
                                            className="flex flex-wrap items-center gap-2"
                                        >
                                            {TIMES.map((time) => (
                                                <Input
                                                    key={time}
                                                    type="time"
                                                    dir="ltr"
                                                    className="w-36"
                                                    aria-label={`${dayName}: ${t(`gym.listing.${time}`)}`}
                                                    value={range[time]}
                                                    onChange={(e) =>
                                                        field.onChange(
                                                            field.value.map(
                                                                (r, i) =>
                                                                    i === index
                                                                        ? {
                                                                              ...r,
                                                                              [time]: e
                                                                                  .target
                                                                                  .value,
                                                                          }
                                                                        : r,
                                                            ),
                                                        )
                                                    }
                                                />
                                            ))}
                                            <Button
                                                type="button"
                                                size="sm"
                                                variant="plain"
                                                onClick={() =>
                                                    field.onChange(
                                                        field.value.filter(
                                                            (_, i) =>
                                                                i !== index,
                                                        ),
                                                    )
                                                }
                                            >
                                                {t('gym.listing.removeHours')}
                                            </Button>
                                        </div>
                                    ))}
                                    {error && (
                                        <p className="text-sm text-error">
                                            {error}
                                        </p>
                                    )}
                                </div>
                                {field.value.length < MAX_RANGES_PER_DAY && (
                                    <Button
                                        type="button"
                                        size="sm"
                                        onClick={() =>
                                            field.onChange([
                                                ...field.value,
                                                field.value.length
                                                    ? {
                                                          opensAt: '',
                                                          closesAt: '',
                                                      }
                                                    : NEW_RANGE,
                                            ])
                                        }
                                    >
                                        {t('gym.listing.addHours')}
                                    </Button>
                                )}
                            </fieldset>
                        )}
                    />
                )
            })}
        </div>
    )
}

export default HoursEditor
