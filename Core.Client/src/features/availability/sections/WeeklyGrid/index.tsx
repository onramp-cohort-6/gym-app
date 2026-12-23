import { useTranslation } from 'react-i18next'
import { PiPlusDuotone, PiTrashDuotone } from 'react-icons/pi'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Spinner from '@/kit/ui/Spinner'
import type { DayOfWeek } from '@/infrastructure/api/gym/coachApi'
import type { WeeklyGridProps } from '../../interfaces'

// Gym weeks start on Monday (see `GymTime` on the server).
const DAYS: DayOfWeek[] = [
    'Monday',
    'Tuesday',
    'Wednesday',
    'Thursday',
    'Friday',
    'Saturday',
    'Sunday',
]

/** Seven day rows, each with its blocks of working hours. Saving replaces the whole week. */
const WeeklyGrid = ({ weekly }: WeeklyGridProps) => {
    const { t } = useTranslation()
    const hasErrors = Object.keys(weekly.errors).length > 0

    return (
        <AdaptiveCard>
            <h5 className="mb-1">{t('availability.weeklyHours')}</h5>
            <p className="mb-4 text-sm text-gray-500">
                {t('availability.weeklyHint')}
            </p>
            {weekly.loadFailed ? (
                <Alert
                    showIcon
                    type="danger"
                    title={t('availability.hoursLoadFailed')}
                >
                    <Button size="sm" onClick={weekly.reload}>
                        {t('availability.retry')}
                    </Button>
                </Alert>
            ) : weekly.isLoading ? (
                <div className="flex justify-center py-8">
                    <Spinner size={32} />
                </div>
            ) : (
                <>
                    <div className="divide-y divide-gray-200 dark:divide-gray-700">
                        {DAYS.map((day) => {
                            const blocks = weekly.blocks.filter(
                                (block) => block.dayOfWeek === day,
                            )
                            return (
                                <div
                                    key={day}
                                    className="flex flex-col gap-2 py-3 md:flex-row md:items-start"
                                >
                                    <div className="w-32 shrink-0 font-semibold md:pt-2">
                                        {t(`availability.days.${day}`)}
                                    </div>
                                    <div className="flex flex-1 flex-col gap-2">
                                        {blocks.length === 0 && (
                                            <span className="text-sm text-gray-500 md:pt-2">
                                                {t('availability.dayOff')}
                                            </span>
                                        )}
                                        {blocks.map((block) => {
                                            const error =
                                                weekly.errors[block.key]
                                            return (
                                                <div key={block.key}>
                                                    <div className="flex items-center gap-2">
                                                        <Input
                                                            type="time"
                                                            size="sm"
                                                            className="w-32"
                                                            aria-label={`${t(`availability.days.${day}`)}: ${t('availability.from')}`}
                                                            invalid={Boolean(
                                                                error,
                                                            )}
                                                            disabled={
                                                                weekly.isSaving
                                                            }
                                                            value={
                                                                block.startTime
                                                            }
                                                            onChange={(event) =>
                                                                weekly.changeBlock(
                                                                    block.key,
                                                                    {
                                                                        startTime:
                                                                            event
                                                                                .target
                                                                                .value,
                                                                    },
                                                                )
                                                            }
                                                        />
                                                        <span>–</span>
                                                        <Input
                                                            type="time"
                                                            size="sm"
                                                            className="w-32"
                                                            aria-label={`${t(`availability.days.${day}`)}: ${t('availability.to')}`}
                                                            invalid={Boolean(
                                                                error,
                                                            )}
                                                            disabled={
                                                                weekly.isSaving
                                                            }
                                                            value={
                                                                block.endTime
                                                            }
                                                            onChange={(event) =>
                                                                weekly.changeBlock(
                                                                    block.key,
                                                                    {
                                                                        endTime:
                                                                            event
                                                                                .target
                                                                                .value,
                                                                    },
                                                                )
                                                            }
                                                        />
                                                        <Button
                                                            size="sm"
                                                            variant="plain"
                                                            icon={
                                                                <PiTrashDuotone />
                                                            }
                                                            disabled={
                                                                weekly.isSaving
                                                            }
                                                            aria-label={t(
                                                                'availability.removeBlock',
                                                            )}
                                                            onClick={() =>
                                                                weekly.removeBlock(
                                                                    block.key,
                                                                )
                                                            }
                                                        />
                                                    </div>
                                                    {error && (
                                                        <p className="mt-1 text-sm text-error">
                                                            {t(
                                                                `availability.errors.${error}`,
                                                            )}
                                                        </p>
                                                    )}
                                                </div>
                                            )
                                        })}
                                    </div>
                                    <Button
                                        size="sm"
                                        icon={<PiPlusDuotone />}
                                        disabled={weekly.isSaving}
                                        onClick={() => weekly.addBlock(day)}
                                    >
                                        {t('availability.addBlock')}
                                    </Button>
                                </div>
                            )
                        })}
                    </div>
                    <div className="mt-4 flex justify-end gap-2">
                        <Button
                            disabled={!weekly.isDirty || weekly.isSaving}
                            onClick={weekly.discard}
                        >
                            {t('availability.discard')}
                        </Button>
                        <Button
                            variant="solid"
                            loading={weekly.isSaving}
                            disabled={!weekly.isDirty || hasErrors}
                            onClick={() => void weekly.save()}
                        >
                            {t('availability.saveHours')}
                        </Button>
                    </div>
                </>
            )}
        </AdaptiveCard>
    )
}

export default WeeklyGrid
