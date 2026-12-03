export type CronScheduleType =
    | 'everyNMinutes'
    | 'everyNHours'
    | 'hourlyAtMinute'
    | 'dailyAtTime'
    | 'weeklyOnDays'
    | 'monthlyOnDay'
    | 'custom'

export const CRON_WEEKDAYS = [
    'MON',
    'TUE',
    'WED',
    'THU',
    'FRI',
    'SAT',
    'SUN',
] as const

export type CronWeekday = (typeof CRON_WEEKDAYS)[number]

export interface CronBuilderModel {
    type: CronScheduleType
    n: number
    minute: number
    hour: number
    daysOfWeek: CronWeekday[]
    dayOfMonth: number | 'L'
    fromHour: number | null
    toHour: number | null
    custom: string
}

export const defaultCronBuilderModel = (): CronBuilderModel => ({
    type: 'everyNMinutes',
    n: 10,
    minute: 0,
    hour: 9,
    daysOfWeek: ['MON'],
    dayOfMonth: 1,
    fromHour: null,
    toHour: null,
    custom: '',
})

const WEEKDAY_SET = new Set<string>(CRON_WEEKDAYS)

function clampInt(value: number, min: number, max: number): number {
    if (!Number.isFinite(value)) return min
    return Math.min(max, Math.max(min, Math.trunc(value)))
}

function parseIntField(value: string, min: number, max: number): number | null {
    if (!/^\d+$/.test(value)) return null
    const parsed = Number(value)
    if (parsed < min || parsed > max) return null
    return parsed
}

function hourWindowField(
    fromHour: number | null,
    toHour: number | null,
): string | null {
    if (fromHour === null || toHour === null) return '*'
    const from = clampInt(fromHour, 0, 23)
    const to = clampInt(toHour, 0, 23)
    if (from === to) return String(from)
    return `${from}-${to}`
}

function parseHourWindow(
    hour: string,
): { from: number; to: number } | '*' | null {
    if (hour === '*') return '*'
    const match = /^(\d{1,2})-(\d{1,2})$/.exec(hour)
    if (!match) return null
    const from = parseIntField(match[1], 0, 23)
    const to = parseIntField(match[2], 0, 23)
    if (from === null || to === null) return null
    return { from, to }
}

function parseWeekdays(field: string): CronWeekday[] | null {
    const parts = field.split(',').map((part) => part.trim().toUpperCase())
    if (!parts.length) return null
    const days: CronWeekday[] = []
    for (const part of parts) {
        if (!WEEKDAY_SET.has(part)) return null
        const day = part as CronWeekday
        if (!days.includes(day)) days.push(day)
    }
    return days.length ? days : null
}

function withWindow(
    model: CronBuilderModel,
    hour: string,
): CronBuilderModel | null {
    const window = parseHourWindow(hour)
    if (window === null) return null
    if (window === '*') {
        return { ...model, fromHour: null, toHour: null }
    }
    return { ...model, fromHour: window.from, toHour: window.to }
}

export function serializeCron(model: CronBuilderModel): string {
    if (model.type === 'custom') return model.custom.trim()

    const minute = clampInt(model.minute, 0, 59)
    const hour = clampInt(model.hour, 0, 23)
    const window = hourWindowField(model.fromHour, model.toHour)

    switch (model.type) {
        case 'everyNMinutes': {
            const n = clampInt(model.n, 1, 59)
            return `0 */${n} ${window ?? '*'} * * *`
        }
        case 'everyNHours': {
            const n = clampInt(model.n, 1, 23)
            const hourField =
                model.fromHour === null || model.toHour === null
                    ? `*/${n}`
                    : `${clampInt(model.fromHour, 0, 23)}-${clampInt(model.toHour, 0, 23)}/${n}`
            return `0 ${minute} ${hourField} * * *`
        }
        case 'hourlyAtMinute':
            return `0 ${minute} ${window ?? '*'} * * *`
        case 'dailyAtTime':
            return `0 ${minute} ${hour} * * *`
        case 'weeklyOnDays': {
            const days = model.daysOfWeek.length
                ? model.daysOfWeek.join(',')
                : 'MON'
            return `0 ${minute} ${hour} * * ${days}`
        }
        case 'monthlyOnDay': {
            const day =
                model.dayOfMonth === 'L'
                    ? 'L'
                    : String(clampInt(Number(model.dayOfMonth), 1, 31))
            return `0 ${minute} ${hour} ${day} * *`
        }
        default:
            return model.custom.trim()
    }
}

export function parseCronExpression(expression: string): CronBuilderModel {
    const defaults = defaultCronBuilderModel()
    const trimmed = expression.trim()
    const asCustom = (): CronBuilderModel => ({
        ...defaults,
        type: 'custom',
        custom: trimmed,
    })
    if (!trimmed) return asCustom()

    const fields = trimmed.split(/\s+/)
    if (fields.length !== 6 || fields[0] !== '0') return asCustom()

    const minute = fields[1]
    const hour = fields[2]
    const dayOfMonth = fields[3]
    const month = fields[4]
    const dayOfWeek = fields[5]
    if (month !== '*') return asCustom()

    const everyMinutes = /^\*\/([1-9]|[1-5]\d)$/.exec(minute)
    if (
        everyMinutes &&
        dayOfMonth === '*' &&
        dayOfWeek === '*' &&
        (/^\*$/.test(hour) || /^\d{1,2}-\d{1,2}$/.test(hour))
    ) {
        const model = withWindow(
            {
                ...defaults,
                type: 'everyNMinutes',
                n: Number(everyMinutes[1]),
                custom: trimmed,
            },
            hour,
        )
        if (model) return model
    }

    const minuteNum = parseIntField(minute, 0, 59)
    if (minuteNum !== null && dayOfMonth === '*' && dayOfWeek === '*') {
        const everyHours = /^\*\/([1-9]|1\d|2[0-3])$/.exec(hour)
        if (everyHours) {
            return {
                ...defaults,
                type: 'everyNHours',
                n: Number(everyHours[1]),
                minute: minuteNum,
                fromHour: null,
                toHour: null,
                custom: trimmed,
            }
        }
        const windowHours = /^(\d{1,2})-(\d{1,2})\/([1-9]|1\d|2[0-3])$/.exec(
            hour,
        )
        if (windowHours) {
            const from = parseIntField(windowHours[1], 0, 23)
            const to = parseIntField(windowHours[2], 0, 23)
            if (from !== null && to !== null) {
                return {
                    ...defaults,
                    type: 'everyNHours',
                    n: Number(windowHours[3]),
                    minute: minuteNum,
                    fromHour: from,
                    toHour: to,
                    custom: trimmed,
                }
            }
        }
        if (hour === '*' || /^\d{1,2}-\d{1,2}$/.test(hour)) {
            const model = withWindow(
                {
                    ...defaults,
                    type: 'hourlyAtMinute',
                    minute: minuteNum,
                    custom: trimmed,
                },
                hour,
            )
            if (model) return model
        }
    }

    const hourNum = parseIntField(hour, 0, 23)
    if (minuteNum !== null && hourNum !== null) {
        if (dayOfMonth === '*' && dayOfWeek === '*') {
            return {
                ...defaults,
                type: 'dailyAtTime',
                minute: minuteNum,
                hour: hourNum,
                custom: trimmed,
            }
        }
        if (dayOfMonth === '*' && dayOfWeek !== '*') {
            const days = parseWeekdays(dayOfWeek)
            if (days) {
                return {
                    ...defaults,
                    type: 'weeklyOnDays',
                    minute: minuteNum,
                    hour: hourNum,
                    daysOfWeek: days,
                    custom: trimmed,
                }
            }
        }
        if (dayOfWeek === '*') {
            if (dayOfMonth === 'L') {
                return {
                    ...defaults,
                    type: 'monthlyOnDay',
                    minute: minuteNum,
                    hour: hourNum,
                    dayOfMonth: 'L',
                    custom: trimmed,
                }
            }
            const day = parseIntField(dayOfMonth, 1, 31)
            if (day !== null) {
                return {
                    ...defaults,
                    type: 'monthlyOnDay',
                    minute: minuteNum,
                    hour: hourNum,
                    dayOfMonth: day,
                    custom: trimmed,
                }
            }
        }
    }

    return asCustom()
}

export function cronModelTime(model: CronBuilderModel): Date {
    const date = new Date()
    date.setHours(
        clampInt(model.hour, 0, 23),
        clampInt(model.minute, 0, 59),
        0,
        0,
    )
    return date
}

export function applyTimeToModel(
    model: CronBuilderModel,
    value: Date | null,
): CronBuilderModel {
    if (!value) return model
    return {
        ...model,
        hour: value.getHours(),
        minute: value.getMinutes(),
    }
}
