import {
    ExpenseStatus,
    LoanStatus,
    SubscriptionStatus,
    BillingCycle,
} from '@/domain/enums'
import { parseApiDate, formatApiDate } from './parseApiDate'

export function formatCurrency(amount: number, currency: string): string {
    return new Intl.NumberFormat('en-US', {
        style: 'currency',
        currency,
    }).format(amount)
}

export function formatDate(iso: string): string {
    return formatApiDate(iso)
}

export function daysUntil(iso: string): number {
    const target = parseApiDate(iso)
    if (!target) return 0
    const diffTime = Math.abs(target.getTime() - new Date().getTime())
    return Math.ceil(diffTime / (1000 * 60 * 60 * 24))
}

export function isOverdue(iso: string): boolean {
    const target = parseApiDate(iso)
    return target ? target.getTime() < new Date().getTime() : false
}

export function expenseStatusLabel(status: ExpenseStatus): string {
    switch (status) {
        case ExpenseStatus.Outstanding:
            return 'Outstanding'
        case ExpenseStatus.FullyPaid:
            return 'Fully Paid'
        case ExpenseStatus.PartiallySettled:
            return 'Partially Settled'
        case ExpenseStatus.Underpaid:
            return 'Underpaid'
        case ExpenseStatus.Overpaid:
            return 'Overpaid'
        default:
            return 'Unknown'
    }
}

export function expenseStatusColor(status: ExpenseStatus): string {
    switch (status) {
        case ExpenseStatus.Outstanding:
            return 'danger'
        case ExpenseStatus.FullyPaid:
            return 'success'
        case ExpenseStatus.PartiallySettled:
            return 'warning'
        case ExpenseStatus.Underpaid:
            return 'warning'
        case ExpenseStatus.Overpaid:
            return 'info'
        default:
            return 'secondary'
    }
}

export function loanStatusLabel(status: LoanStatus): string {
    switch (status) {
        case LoanStatus.Active:
            return 'Active'
        case LoanStatus.Completed:
            return 'Completed'
        case LoanStatus.Defaulted:
            return 'Defaulted'
        default:
            return 'Unknown'
    }
}

export function loanStatusColor(status: LoanStatus): string {
    switch (status) {
        case LoanStatus.Active:
            return 'primary'
        case LoanStatus.Completed:
            return 'success'
        case LoanStatus.Defaulted:
            return 'danger'
        default:
            return 'secondary'
    }
}

export function jam3eyeStatusLabel(status: number): string {
    switch (status) {
        case 1:
            return 'Active'
        case 2:
            return 'Completed'
        case 3:
            return 'Cancelled'
        default:
            return 'Unknown'
    }
}

export function jam3eyeStatusColor(status: number): string {
    switch (status) {
        case 1:
            return 'primary'
        case 2:
            return 'success'
        case 3:
            return 'danger'
        default:
            return 'secondary'
    }
}

export function subscriptionStatusLabel(status: SubscriptionStatus): string {
    switch (status) {
        case SubscriptionStatus.Active:
            return 'Active'
        case SubscriptionStatus.Cancelled:
            return 'Cancelled'
        case SubscriptionStatus.Paused:
            return 'Paused'
        case SubscriptionStatus.Trial:
            return 'Trial'
        default:
            return 'Unknown'
    }
}

export function billingCycleLabel(cycle: BillingCycle): string {
    switch (cycle) {
        case BillingCycle.Monthly:
            return 'Monthly'
        case BillingCycle.Yearly:
            return 'Yearly'
        case BillingCycle.Weekly:
            return 'Weekly'
        case BillingCycle.Quarterly:
            return 'Quarterly'
        default:
            return 'Unknown'
    }
}
