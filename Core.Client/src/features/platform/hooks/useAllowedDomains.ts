import { createElement, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetFlaggedMembers,
    apiSetAllowedDomains,
} from '@/infrastructure/api/platformApi'
import type { FlaggedMember } from '@/infrastructure/api/platformApi'
import type { AllowedDomainsState } from '../interfaces'

/** Allowed email domains of a Managed organisation, plus the members they would flag. */
const useAllowedDomains = (): AllowedDomainsState => {
    const { t } = useTranslation()
    const [flagged, setFlagged] = useState<FlaggedMember[]>([])
    const [isSaving, setSaving] = useState(false)

    const loadFlagged = async (workspaceId: string | null) => {
        setFlagged([])
        if (!workspaceId) return
        try {
            const res = await apiGetFlaggedMembers(workspaceId)
            setFlagged(res.data ?? [])
        } catch (err) {
            showApiErrorToast(err, t('platform.domains.loadFailed'))
        }
    }

    const saveDomains = async (workspaceId: string, domains: string[]) => {
        setSaving(true)
        try {
            await apiSetAllowedDomains(workspaceId, domains)
            toast.push(
                createElement(Notification, {
                    title: t('platform.domains.saved'),
                    type: 'success',
                }),
            )
            await loadFlagged(workspaceId)
        } catch (err) {
            showApiErrorToast(err, t('platform.domains.saveFailed'))
        } finally {
            setSaving(false)
        }
    }

    return {
        flaggedMembers: flagged,
        isDomainsSaving: isSaving,
        loadFlaggedMembers: loadFlagged,
        saveAllowedDomains: saveDomains,
    }
}

export default useAllowedDomains
