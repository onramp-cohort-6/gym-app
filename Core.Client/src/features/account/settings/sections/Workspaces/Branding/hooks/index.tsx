import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import {
    apiDeleteMyWorkspaceLogo,
    apiGetMyWorkspaceSettings,
    apiUpdateMyWorkspaceSettings,
    apiUploadMyWorkspaceLogo,
} from '@/infrastructure/api/workspaceApi'
import type { WorkspaceSettings } from '@/infrastructure/api/workspaceApi'
import type {
    BrandingOption,
    BrandingProps,
    BrandingState,
} from '../interfaces'

function supportedValues(key: 'timeZone' | 'currency'): string[] {
    try {
        return Intl.supportedValuesOf(key)
    } catch {
        return []
    }
}

function toOptions(values: string[], current: string | null): BrandingOption[] {
    const all =
        current && !values.includes(current) ? [current, ...values] : values
    return all.map((v) => ({ value: v, label: v }))
}

/** State and actions behind the branding section of the manage-workspace drawer. */
export default function useBranding({
    open,
    isCurrent,
    requireTimeZone = false,
    onChanged,
}: BrandingProps): BrandingState {
    const { t } = useTranslation()
    const [saved, setSaved] = useState<WorkspaceSettings | null>(null)
    const [isLoading, setIsLoading] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const [isLogoBusy, setIsLogoBusy] = useState(false)
    const [displayName, setDisplayName] = useState('')
    const [timeZone, setTimeZone] = useState<string | null>(null)
    const [currency, setCurrency] = useState<string | null>(null)

    const apply = (settings: WorkspaceSettings) => {
        setSaved(settings)
        setDisplayName(settings.displayName ?? '')
        setTimeZone(settings.timeZone)
        setCurrency(settings.currency)
    }

    useEffect(() => {
        if (!open || !isCurrent) return
        setIsLoading(true)
        apiGetMyWorkspaceSettings()
            .then((res) => {
                if (res.data) apply(res.data)
            })
            .catch(() => undefined)
            .finally(() => setIsLoading(false))
    }, [open, isCurrent])

    const timeZoneOptions = useMemo(
        () => toOptions(supportedValues('timeZone'), saved?.timeZone ?? null),
        [saved?.timeZone],
    )
    const currencyOptions = useMemo(
        () => toOptions(supportedValues('currency'), saved?.currency ?? null),
        [saved?.currency],
    )

    const isDirty =
        saved !== null &&
        (displayName.trim() !== (saved.displayName ?? '') ||
            timeZone !== saved.timeZone ||
            currency !== saved.currency)

    const notify = (title: string) =>
        toast.push(<Notification title={title} type="success" />, {
            placement: 'top-center',
        })

    const onSave = async () => {
        setIsSaving(true)
        try {
            const res = await apiUpdateMyWorkspaceSettings({
                displayName: displayName.trim() || null,
                timeZone,
                currency,
            })
            if (res.data) apply(res.data)
            notify(t('workspaceBranding.saved'))
            onChanged()
        } catch (error) {
            showErrorToast(error, t('workspaceBranding.saveFailed'))
        } finally {
            setIsSaving(false)
        }
    }

    const onUploadLogo = async (file: File) => {
        setIsLogoBusy(true)
        try {
            const res = await apiUploadMyWorkspaceLogo(file)
            const url = res.data ?? null
            setSaved((prev) => (prev ? { ...prev, logoUrl: url } : prev))
            notify(t('workspaceBranding.logoSaved'))
            onChanged()
        } catch (error) {
            showErrorToast(error, t('workspaceBranding.logoFailed'))
        } finally {
            setIsLogoBusy(false)
        }
    }

    const onRemoveLogo = async () => {
        setIsLogoBusy(true)
        try {
            await apiDeleteMyWorkspaceLogo()
            setSaved((prev) => (prev ? { ...prev, logoUrl: null } : prev))
            notify(t('workspaceBranding.logoRemoved'))
            onChanged()
        } catch (error) {
            showErrorToast(error, t('workspaceBranding.logoFailed'))
        } finally {
            setIsLogoBusy(false)
        }
    }

    return {
        isLoading,
        isSaving,
        isLogoBusy,
        displayName,
        timeZone,
        currency,
        logoUrl: saved?.logoUrl ?? null,
        timeZoneOptions,
        currencyOptions,
        isDirty,
        isTimeZoneMissing: requireTimeZone && saved !== null && !timeZone,
        onDisplayNameChange: setDisplayName,
        onTimeZoneChange: setTimeZone,
        onCurrencyChange: setCurrency,
        onSave,
        onUploadLogo,
        onRemoveLogo,
    }
}
