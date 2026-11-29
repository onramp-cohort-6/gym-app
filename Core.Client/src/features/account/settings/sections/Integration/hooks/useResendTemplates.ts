import { useCallback, useEffect, useState } from 'react'
import { apiGetResendTemplates } from '@/infrastructure/api/accountApi'
import type { ResendPublishedTemplate } from '@/domain/interfaces/IAccountSettings'

export interface ResendTemplatesState {
    templates: ResendPublishedTemplate[]
    loading: boolean
    /** A friendly reason the list is unavailable (for example a sending-only key), or null. */
    unavailableReason: string | null
    reload: () => Promise<void>
}

const UNAVAILABLE =
    'The list of templates from Resend is not available right now. You can still add a template by its alias below.'

/**
 * Loads the published templates of the Resend account behind the saved key. Only loads when a key
 * is saved; any failure (for example a sending-only key that cannot list templates) becomes a
 * friendly note instead of an error, because adding a template by alias still works.
 */
export const useResendTemplates = (
    integrationId: string,
    enabled: boolean,
): ResendTemplatesState => {
    const [templates, setTemplates] = useState<ResendPublishedTemplate[]>([])
    const [loading, setLoading] = useState(false)
    const [unavailableReason, setUnavailableReason] = useState<string | null>(
        null,
    )

    const reload = useCallback(async () => {
        if (!enabled) return
        setLoading(true)
        try {
            const res = await apiGetResendTemplates(integrationId)
            setTemplates(res.data?.templates ?? [])
            setUnavailableReason(res.data?.error ? UNAVAILABLE : null)
        } catch {
            setTemplates([])
            setUnavailableReason(UNAVAILABLE)
        } finally {
            setLoading(false)
        }
    }, [integrationId, enabled])

    useEffect(() => {
        void reload()
    }, [reload])

    return { templates, loading, unavailableReason, reload }
}
