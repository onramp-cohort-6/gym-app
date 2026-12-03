import { useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import {
    apiCreateWebhook,
    apiDeleteWebhook,
    apiGetWebhookEventTypes,
    apiGetWebhooks,
    apiRotateWebhookSecret,
    apiSendWebhookTest,
    apiUpdateWebhook,
} from '@/infrastructure/api/webhookApi'
import type {
    WebhookEndpoint,
    WebhookEventType,
} from '@/infrastructure/api/webhookApi'
import type {
    WebhookFormValues,
    WebhooksProps,
    WebhooksState,
} from '../interfaces'

/** State and actions behind the webhooks section of the manage-workspace drawer. */
export default function useWebhooks({
    workspaceId,
    open,
}: WebhooksProps): WebhooksState {
    const { t } = useTranslation()
    const [webhooks, setWebhooks] = useState<WebhookEndpoint[]>([])
    const [eventTypes, setEventTypes] = useState<WebhookEventType[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [busyIds, setBusyIds] = useState<Set<string>>(new Set())
    const [formTarget, setFormTarget] = useState<
        WebhookEndpoint | 'new' | null
    >(null)
    const [isSaving, setIsSaving] = useState(false)
    const [revealedSecret, setRevealedSecret] = useState<{
        name: string
        secret: string
    } | null>(null)
    const [deleteTarget, setDeleteTarget] = useState<WebhookEndpoint | null>(
        null,
    )
    const [rotateTarget, setRotateTarget] = useState<WebhookEndpoint | null>(
        null,
    )
    const [logTarget, setLogTarget] = useState<WebhookEndpoint | null>(null)

    const load = useCallback(() => {
        setIsLoading(true)
        apiGetWebhooks(workspaceId)
            .then((res) => setWebhooks(res.data ?? []))
            .catch(() => setWebhooks([]))
            .finally(() => setIsLoading(false))
    }, [workspaceId])

    useEffect(() => {
        if (!open) return
        load()
        apiGetWebhookEventTypes(workspaceId)
            .then((res) => setEventTypes(res.data ?? []))
            .catch(() => setEventTypes([]))
    }, [open, workspaceId, load])

    const notify = (title: string, type: 'success' | 'warning' = 'success') =>
        toast.push(<Notification title={title} type={type} />, {
            placement: 'top-center',
        })

    const withBusy = async (id: string, action: () => Promise<void>) => {
        setBusyIds((prev) => new Set(prev).add(id))
        try {
            await action()
        } finally {
            setBusyIds((prev) => {
                const next = new Set(prev)
                next.delete(id)
                return next
            })
        }
    }

    const onSubmitForm = async (values: WebhookFormValues) => {
        const target = formTarget
        if (!target) return
        setIsSaving(true)
        try {
            if (target === 'new') {
                const res = await apiCreateWebhook(workspaceId, values)
                if (res.data)
                    setRevealedSecret({
                        name: res.data.webhook.name,
                        secret: res.data.secret,
                    })
                notify(t('policy.webhooks.created'))
            } else {
                await apiUpdateWebhook(workspaceId, target.id, {
                    ...values,
                    isEnabled: target.isEnabled,
                })
                notify(t('policy.webhooks.saved'))
            }
            setFormTarget(null)
            load()
        } catch (error) {
            showErrorToast(error, t('policy.webhooks.saveFailed'))
        } finally {
            setIsSaving(false)
        }
    }

    const onToggleEnabled = (webhook: WebhookEndpoint) =>
        withBusy(webhook.id, async () => {
            try {
                await apiUpdateWebhook(workspaceId, webhook.id, {
                    name: webhook.name,
                    url: webhook.url,
                    eventTypes: webhook.eventTypes,
                    isEnabled: !webhook.isEnabled,
                })
                load()
            } catch (error) {
                showErrorToast(error, t('policy.webhooks.saveFailed'))
            }
        })

    const onTest = (webhook: WebhookEndpoint) =>
        withBusy(webhook.id, async () => {
            try {
                const res = await apiSendWebhookTest(workspaceId, webhook.id)
                const delivery = res.data?.delivery
                if (delivery?.status === 'Succeeded')
                    notify(
                        t('policy.webhooks.testSucceeded', {
                            code: delivery.lastStatusCode ?? '',
                        }),
                    )
                else
                    notify(
                        t('policy.webhooks.testFailed', {
                            reason:
                                delivery?.lastError ??
                                String(delivery?.lastStatusCode ?? ''),
                        }),
                        'warning',
                    )
                load()
            } catch (error) {
                showErrorToast(error, t('policy.webhooks.testError'))
            }
        })

    const onConfirmDelete = async () => {
        const target = deleteTarget
        if (!target) return
        await withBusy(target.id, async () => {
            try {
                await apiDeleteWebhook(workspaceId, target.id)
                notify(t('policy.webhooks.deleted'))
                setDeleteTarget(null)
                load()
            } catch (error) {
                showErrorToast(error, t('policy.webhooks.deleteFailed'))
            }
        })
    }

    const onConfirmRotate = async () => {
        const target = rotateTarget
        if (!target) return
        await withBusy(target.id, async () => {
            try {
                const res = await apiRotateWebhookSecret(workspaceId, target.id)
                if (res.data)
                    setRevealedSecret({
                        name: res.data.webhook.name,
                        secret: res.data.secret,
                    })
                setRotateTarget(null)
                load()
            } catch (error) {
                showErrorToast(error, t('policy.webhooks.rotateFailed'))
            }
        })
    }

    return {
        webhooks,
        eventTypes,
        isLoading,
        busyIds,
        formTarget,
        isSaving,
        revealedSecret,
        deleteTarget,
        rotateTarget,
        logTarget,
        onOpenCreate: () => setFormTarget('new'),
        onOpenEdit: setFormTarget,
        onCloseForm: () => setFormTarget(null),
        onSubmitForm,
        onToggleEnabled,
        onTest,
        onAskDelete: setDeleteTarget,
        onConfirmDelete,
        onAskRotate: setRotateTarget,
        onConfirmRotate,
        onCloseSecret: () => setRevealedSecret(null),
        onOpenLog: setLogTarget,
        onCloseLog: () => setLogTarget(null),
    }
}
