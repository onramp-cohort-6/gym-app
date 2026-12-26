import { useEffect, useState } from 'react'
import { apiGetMyWorkspaces } from '@/infrastructure/api/workspaceApi'

/** The session gym's currency code. Null until it is read, when the gym has none, or when the read fails. */
export default function useGymCurrency(): string | null {
    const [currency, setCurrency] = useState<string | null>(null)

    useEffect(() => {
        let cancelled = false
        apiGetMyWorkspaces()
            .then((res) => {
                const current = res.data?.find((w) => w.isCurrent)
                if (!cancelled) setCurrency(current?.currency ?? null)
            })
            // Amounts then show without a currency.
            .catch(() => undefined)
        return () => {
            cancelled = true
        }
    }, [])

    return currency
}
