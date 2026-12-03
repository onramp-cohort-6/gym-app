import { useTranslation } from 'react-i18next'
import {
    Alert,
    Button,
    Dialog,
    Input,
    Select,
    Switcher,
    TimeInput,
} from '@/kit/ui'
import { formatLocalDateTime } from '@/features/jobs/hooks/jobPresentation'
import useCronBuilderDialog from '@/features/jobs/JobDetail/sections/CronBuilderDialog/hooks'
import type {
    CronBuilderDialogProps,
    CronDayOption,
    CronTypeOption,
    CronWeekdayOption,
} from '@/features/jobs/JobDetail/sections/CronBuilderDialog/interfaces'
import type { CronWeekday } from '@/features/jobs/JobDetail/sections/CronBuilderDialog/hooks/cronExpression'
import LedgerSheet from '@/components/ledger/LedgerSheet'
import useIsPhone from '@/hooks/useIsPhone'
import '@/features/jobs/JobDetail/sections/CronBuilderDialog/styles/index.css'

export default function CronBuilderDialog(props: CronBuilderDialogProps) {
    const { t } = useTranslation()
    const isPhone = useIsPhone()
    const view = useCronBuilderDialog(props)
    const selectedType =
        view.typeOptions.find((option) => option.value === view.model.type) ??
        null
    const selectedDays = view.weekdayOptions.filter((option) =>
        view.model.daysOfWeek.includes(option.value as CronWeekday),
    )
    const selectedDay =
        view.dayOptions.find(
            (option) => option.value === String(view.model.dayOfMonth),
        ) ?? null
    const previewError =
        view.preview.error ||
        (!view.expression ? t('jobs.cronBuilder.noExpression') : '')

    const content = (
        <div className="flex min-h-0 flex-1 flex-col p-1 md:p-8">
            <h5 className="text-lg font-semibold mb-6">
                {t('jobs.cronBuilder.title')}
            </h5>
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 flex-1 min-h-0 overflow-y-auto">
                <div className="flex flex-col gap-4">
                    <label className="flex flex-col gap-1 text-sm">
                        {t('jobs.cronBuilder.scheduleType')}
                        <Select<CronTypeOption>
                            options={view.typeOptions}
                            value={selectedType}
                            onChange={(option) => {
                                if (option) view.setType(option.value)
                            }}
                        />
                    </label>
                    {view.model.type === 'everyNMinutes' && (
                        <label className="flex flex-col gap-1 text-sm">
                            {t('jobs.cronBuilder.nMinutes')}
                            <Input
                                type="number"
                                min={1}
                                max={59}
                                value={view.model.n}
                                onChange={(e) =>
                                    view.update({
                                        n: Number(e.target.value),
                                    })
                                }
                            />
                        </label>
                    )}
                    {view.model.type === 'everyNHours' && (
                        <>
                            <label className="flex flex-col gap-1 text-sm">
                                {t('jobs.cronBuilder.nHours')}
                                <Input
                                    type="number"
                                    min={1}
                                    max={23}
                                    value={view.model.n}
                                    onChange={(e) =>
                                        view.update({
                                            n: Number(e.target.value),
                                        })
                                    }
                                />
                            </label>
                            <label className="flex flex-col gap-1 text-sm">
                                {t('jobs.cronBuilder.atMinute')}
                                <Input
                                    type="number"
                                    min={0}
                                    max={59}
                                    value={view.model.minute}
                                    onChange={(e) =>
                                        view.update({
                                            minute: Number(e.target.value),
                                        })
                                    }
                                />
                            </label>
                        </>
                    )}
                    {view.model.type === 'hourlyAtMinute' && (
                        <label className="flex flex-col gap-1 text-sm">
                            {t('jobs.cronBuilder.atMinute')}
                            <Input
                                type="number"
                                min={0}
                                max={59}
                                value={view.model.minute}
                                onChange={(e) =>
                                    view.update({
                                        minute: Number(e.target.value),
                                    })
                                }
                            />
                        </label>
                    )}
                    {(view.model.type === 'dailyAtTime' ||
                        view.model.type === 'weeklyOnDays' ||
                        view.model.type === 'monthlyOnDay') && (
                        <label className="flex flex-col gap-1 text-sm">
                            {t('jobs.cronBuilder.time')}
                            <TimeInput
                                format="24"
                                value={view.timeValue}
                                onChange={view.setTime}
                            />
                        </label>
                    )}
                    {view.model.type === 'weeklyOnDays' && (
                        <label className="flex flex-col gap-1 text-sm">
                            {t('jobs.cronBuilder.days')}
                            <Select<CronWeekdayOption, true>
                                isMulti
                                options={view.weekdayOptions}
                                value={selectedDays}
                                onChange={(options) =>
                                    view.update({
                                        daysOfWeek: (options ?? []).map(
                                            (option) =>
                                                option.value as CronWeekday,
                                        ),
                                    })
                                }
                            />
                        </label>
                    )}
                    {view.model.type === 'monthlyOnDay' && (
                        <label className="flex flex-col gap-1 text-sm">
                            {t('jobs.cronBuilder.dayOfMonth')}
                            <Select<CronDayOption>
                                options={view.dayOptions}
                                value={selectedDay}
                                onChange={(option) => {
                                    if (!option) return
                                    view.update({
                                        dayOfMonth:
                                            option.value === 'L'
                                                ? 'L'
                                                : Number(option.value),
                                    })
                                }}
                            />
                        </label>
                    )}
                    {view.model.type === 'custom' && (
                        <label className="flex flex-col gap-1 text-sm">
                            {t('jobs.cronBuilder.custom')}
                            <Input
                                textArea
                                rows={3}
                                placeholder={t(
                                    'jobs.cronBuilder.customPlaceholder',
                                )}
                                value={view.model.custom}
                                onChange={(e) =>
                                    view.update({ custom: e.target.value })
                                }
                            />
                            <span className="text-xs text-gray-500">
                                {t('jobs.cronBuilder.customHelper')}
                            </span>
                        </label>
                    )}
                    {view.showWindow && (
                        <div className="flex flex-col gap-2">
                            <label className="flex items-center gap-2 text-sm">
                                <Switcher
                                    checked={view.windowEnabled}
                                    onChange={view.toggleWindow}
                                />
                                {t('jobs.cronBuilder.onlyBetween')}
                            </label>
                            {view.windowEnabled && (
                                <div className="grid grid-cols-2 gap-3">
                                    <label className="flex flex-col gap-1 text-sm">
                                        {t('jobs.cronBuilder.fromHour')}
                                        <Input
                                            type="number"
                                            min={0}
                                            max={23}
                                            value={view.model.fromHour ?? 0}
                                            onChange={(e) =>
                                                view.update({
                                                    fromHour: Number(
                                                        e.target.value,
                                                    ),
                                                })
                                            }
                                        />
                                    </label>
                                    <label className="flex flex-col gap-1 text-sm">
                                        {t('jobs.cronBuilder.toHour')}
                                        <Input
                                            type="number"
                                            min={0}
                                            max={23}
                                            value={view.model.toHour ?? 0}
                                            onChange={(e) =>
                                                view.update({
                                                    toHour: Number(
                                                        e.target.value,
                                                    ),
                                                })
                                            }
                                        />
                                    </label>
                                </div>
                            )}
                        </div>
                    )}
                </div>
                <div className="cron-builder-preview rounded-xl p-4 flex flex-col gap-3">
                    <h6>{t('jobs.cronBuilder.preview')}</h6>
                    <p className="font-mono text-sm break-all">
                        {view.expression || t('jobs.cronBuilder.noExpression')}
                    </p>
                    {previewError && !view.preview.isValid ? (
                        <p className="text-sm text-red-600">{previewError}</p>
                    ) : (
                        <p className="text-sm text-gray-600 dark:text-gray-300">
                            {view.preview.description}
                        </p>
                    )}
                    {view.preview.isValid && (
                        <>
                            <p className="text-sm font-medium">
                                {t('jobs.cronBuilder.nextRuns')}
                            </p>
                            <ul className="text-sm flex flex-col gap-1">
                                {view.preview.nextOccurrences.map(
                                    (occurrence) => (
                                        <li key={occurrence}>
                                            {formatLocalDateTime(occurrence)}
                                        </li>
                                    ),
                                )}
                            </ul>
                        </>
                    )}
                    <p className="text-xs text-gray-500">
                        {t('jobs.cronBuilder.timesIn', { zone: view.zone })}
                    </p>
                </div>
            </div>
            {props.error && (
                <Alert showIcon type="danger" className="mt-6">
                    {props.error}
                </Alert>
            )}
            <div className="flex justify-end gap-2 mt-6">
                <Button disabled={props.saving} onClick={props.onClose}>
                    {t('jobs.cronBuilder.close')}
                </Button>
                <Button
                    variant="solid"
                    loading={props.saving}
                    disabled={
                        props.saving ||
                        !view.preview.isValid ||
                        !view.expression
                    }
                    onClick={() => props.onUse(view.expression)}
                >
                    {t('jobs.cronBuilder.useExpression')}
                </Button>
            </div>
        </div>
    )

    if (isPhone) {
        return (
            <LedgerSheet
                isOpen={props.isOpen}
                title={t('jobs.cronBuilder.title')}
                onClose={props.onClose}
            >
                {content}
            </LedgerSheet>
        )
    }

    return (
        <Dialog
            isOpen={props.isOpen}
            width={920}
            contentClassName="flex flex-col overflow-hidden"
            onClose={props.onClose}
        >
            {content}
        </Dialog>
    )
}
