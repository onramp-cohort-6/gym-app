import { useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import {
    apiCreateApiKey,
    apiGetApiKeyScopes,
    apiGetApiKeys,
    apiRevokeApiKey,
} from '@/infrastructure/api/apiKeyApi'
import type {
    ApiKeyScope,
    ApiKeySummary,
    CreatedApiKey,
} from '@/infrastructure/api/apiKeyApi'
import type { ApiKeysProps, ApiKeysState } from '../interfaces'

/** State and actions behind the API-keys section of the manage-workspace drawer. */
export default function useApiKeys({ open }: ApiKeysProps): ApiKeysState {
    const { t } = useTranslation()
    const [keys, setKeys] = useState<ApiKeySummary[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [busyIds, setBusyIds] = useState<Set<string>>(new Set())
    const [isCreateOpen, setIsCreateOpen] = useState(false)
    const [name, setName] = useState('')
    const [scopes, setScopes] = useState<ApiKeyScope[]>([])
    const [selectedScopes, setSelectedScopes] = useState<string[]>([])
    const [expiryDays, setExpiryDays] = useState<number | null>(null)
    const [isCreating, setIsCreating] = useState(false)
    const [created, setCreated] = useState<CreatedApiKey | null>(null)
    const [revokeTarget, setRevokeTarget] = useState<ApiKeySummary | null>(null)

    const load = useCallback(() => {
        setIsLoading(true)
        apiGetApiKeys()
            .then((res) => setKeys(res.data ?? []))
            .catch(() => setKeys([]))
            .finally(() => setIsLoading(false))
    }, [])

    useEffect(() => {
        if (!open) return
        load()
    }, [open, load])

    const notify = (title: string) =>
        toast.push(<Notification title={title} type="success" />, {
            placement: 'top-center',
        })

    const onOpenCreate = () => {
        setName('')
        setSelectedScopes([])
        setExpiryDays(null)
        setCreated(null)
        setIsCreateOpen(true)
        apiGetApiKeyScopes()
            .then((res) => setScopes(res.data ?? []))
            .catch(() => setScopes([]))
    }

    // Closing drops the plaintext key from memory: it cannot be shown again.
    const onCloseCreate = () => {
        setIsCreateOpen(false)
        setCreated(null)
    }

    const onToggleScope = (scope: string, checked: boolean) =>
        setSelectedScopes((prev) =>
            checked
                ? [...prev.filter((s) => s !== scope), scope]
                : prev.filter((s) => s !== scope),
        )

    const onCreate = async () => {
        if (!name.trim() || selectedScopes.length === 0) return
        setIsCreating(true)
        try {
            const res = await apiCreateApiKey({
                name: name.trim(),
                scopes: selectedScopes,
                expiresInDays: expiryDays,
            })
            setCreated(res.data ?? null)
            load()
        } catch (error) {
            showErrorToast(error, t('policy.apiKeys.createFailed'))
        } finally {
            setIsCreating(false)
        }
    }

    const onCopyKey = async () => {
        if (!created) return
        try {
            await navigator.clipboard.writeText(created.key)
            notify(t('policy.apiKeys.copied'))
        } catch {
            // Clipboard unavailable: the key stays selectable in the field.
        }
    }

    const onConfirmRevoke = async () => {
        const target = revokeTarget
        if (!target) return
        setBusyIds((prev) => new Set(prev).add(target.id))
        try {
            await apiRevokeApiKey(target.id)
            notify(t('policy.apiKeys.revoked', { name: target.name }))
            setRevokeTarget(null)
            load()
        } catch (error) {
            showErrorToast(error, t('policy.apiKeys.revokeFailed'))
        } finally {
            setBusyIds((prev) => {
                const next = new Set(prev)
                next.delete(target.id)
                return next
            })
        }
    }

    return {
        keys,
        isLoading,
        busyIds,
        isCreateOpen,
        name,
        scopes,
        selectedScopes,
        expiryDays,
        isCreating,
        created,
        onOpenCreate,
        onCloseCreate,
        onNameChange: setName,
        onToggleScope,
        onExpiryChange: setExpiryDays,
        onCreate,
        onCopyKey,
        revokeTarget,
        onAskRevoke: setRevokeTarget,
        onCancelRevoke: () => setRevokeTarget(null),
        onConfirmRevoke,
    }
}
