import { formatApiDate } from './parseApiDate'

export function formatCurrency(amount: number, currency: string): string {
    return new Intl.NumberFormat('en-US', {
        style: 'currency',
        currency,
    }).format(amount)
}

export function formatDate(iso: string): string {
    return formatApiDate(iso)
}
