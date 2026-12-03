import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { apiDescribeCron, browserTimeZone } from '@/infrastructure/api/jobApi'
import type { DescribeCronResponse } from '@/infrastructure/api/jobApi'
import {
    applyTimeToModel,
    CRON_WEEKDAYS,
    cronModelTime,
    defaultCronBuilderModel,
    parseCronExpression,
    serializeCron,
} from '@/features/jobs/JobDetail/sections/CronBuilderDialog/hooks/cronExpression'
import type { CronBuilderModel } from '@/features/jobs/JobDetail/sections/CronBuilderDialog/hooks/cronExpression'
import type {
    CronBuilderDialogProps,
    CronDayOption,
    CronTypeOption,
    CronWeekdayOption,
} from '@/features/jobs/JobDetail/sections/CronBuilderDialog/interfaces'

const EMPTY_PREVIEW: DescribeCronResponse = {
    isValid: false,
    description: null,
    nextOccurrences: [],
    error: null,
}

export default function useCronBuilderDialog(props: CronBuilderDialogProps) {
    const { t } = useTranslation()
    const zone = browserTimeZone()
    const [model, setModel] = useState<CronBuilderModel>(
        defaultCronBuilderModel(),
    )
    const [preview, setPreview] = useState<DescribeCronResponse>(EMPTY_PREVIEW)
    const expression = serializeCron(model)

    useEffect(() => {
        if (!props.isOpen) return
        setModel(parseCronExpression(props.expression))
        setPreview(EMPTY_PREVIEW)
    }, [props.isOpen, props.expression])

    useEffect(() => {
        if (!props.isOpen) return
        if (!expression) {
            setPreview(EMPTY_PREVIEW)
            return
        }
        let cancelled = false
        const handle = window.setTimeout(() => {
            void apiDescribeCron({
                cronExpression: expression,
                timeZoneId: zone,
            })
                .then((result) => {
                    if (cancelled) return
                    setPreview(
                        result.data ?? {
                            ...EMPTY_PREVIEW,
                            error: t('jobs.cronBuilder.noExpression'),
                        },
                    )
                })
                .catch(() => {
                    if (cancelled) return
                    setPreview({
                        ...EMPTY_PREVIEW,
                        error: t('jobs.cronBuilder.noExpression'),
                    })
                })
        }, 300)
        return () => {
            cancelled = true
            window.clearTimeout(handle)
        }
    }, [expression, props.isOpen, t, zone])

    const typeOptions: CronTypeOption[] = useMemo(
        () => [
            {
                value: 'everyNMinutes',
                label: t('jobs.cronBuilder.everyNMinutes'),
            },
            { value: 'everyNHours', label: t('jobs.cronBuilder.everyNHours') },
            {
                value: 'hourlyAtMinute',
                label: t('jobs.cronBuilder.hourlyAtMinute'),
            },
            { value: 'dailyAtTime', label: t('jobs.cronBuilder.dailyAtTime') },
            {
                value: 'weeklyOnDays',
                label: t('jobs.cronBuilder.weeklyOnDays'),
            },
            {
                value: 'monthlyOnDay',
                label: t('jobs.cronBuilder.monthlyOnDay'),
            },
            { value: 'custom', label: t('jobs.cronBuilder.custom') },
        ],
        [t],
    )

    const weekdayOptions: CronWeekdayOption[] = useMemo(
        () => CRON_WEEKDAYS.map((day) => ({ value: day, label: day })),
        [],
    )

    const dayOptions: CronDayOption[] = useMemo(() => {
        const days: CronDayOption[] = Array.from({ length: 31 }, (_, i) => ({
            value: String(i + 1),
            label: String(i + 1),
        }))
        days.push({ value: 'L', label: t('jobs.cronBuilder.lastDay') })
        return days
    }, [t])

    const showWindow =
        model.type === 'everyNMinutes' ||
        model.type === 'everyNHours' ||
        model.type === 'hourlyAtMinute'

    return {
        model,
        expression,
        preview,
        zone,
        typeOptions,
        weekdayOptions,
        dayOptions,
        showWindow,
        timeValue: cronModelTime(model),
        windowEnabled: model.fromHour !== null && model.toHour !== null,
        update: (patch: Partial<CronBuilderModel>) =>
            setModel((prev) => ({ ...prev, ...patch })),
        setType: (type: CronBuilderModel['type']) =>
            setModel((prev) => ({ ...prev, type })),
        setTime: (value: Date | null) =>
            setModel((prev) => applyTimeToModel(prev, value)),
        toggleWindow: (enabled: boolean) =>
            setModel((prev) => ({
                ...prev,
                fromHour: enabled ? (prev.fromHour ?? 9) : null,
                toHour: enabled ? (prev.toHour ?? 17) : null,
            })),
    }
}
