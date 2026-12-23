import dayjs from 'dayjs'
import { parseGymDate, parseTimestamp } from '@/infrastructure/api/gym/dates'

/** A UTC timestamp in the viewer's time zone. */
export const showTimestamp = (value: string) =>
    dayjs(parseTimestamp(value)).format('D MMM YYYY, HH:mm')

/** A gym-local day, written as it is: no time zone is applied. */
export function showGymDate(value: string): string {
    const { year, month, day } = parseGymDate(value)
    return dayjs(new Date(year, month - 1, day)).format('D MMM YYYY')
}

/** Two decimals, with the gym's currency when it has one. */
export function showMoney(amount: number, currency: string | null): string {
    const number = amount.toFixed(2)
    return currency ? `${number} ${currency}` : number
}
