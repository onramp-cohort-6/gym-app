import { useCallback, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import {
    apiGetWebhookDeliveries,
    apiGetWebhookDelivery,
} from '@/infrastructure/api/webhookApi'
import type {
    WebhookDeliveryDetail,
    WebhookDeliveryStatus,
    WebhookDeliverySummary,
} from '@/infrastructure/api/webhookApi'
import type {
    WebhookDeliveryLogProps,
    WebhookDeliveryLogState,
} from '../interfaces'

const PAGE_SIZE = 10

/** State behind the delivery log of one webhook endpoint (paged list, status filter, attempt detail). */
export default function useWebhookDeliveryLog({
    workspaceId,
    webhook,
}: WebhookDeliveryLogProps): WebhookDeliveryLogState {
    const { t } = useTranslation()
    const webhookId = webhook?.id ?? null
    const [items, setItems] = useState<WebhookDeliverySummary[]>([])
    const [totalCount, setTotalCount] = useState(0)
    const [page, setPage] = useState(1)
    const [status, setStatus] = useState<WebhookDeliveryStatus | undefined>()
    const [isLoading, setIsLoading] = useState(false)
    const [detail, setDetail] = useState<WebhookDeliveryDetail | null>(null)
    const [isLoadingDetail, setIsLoadingDetail] = useState(false)

    const load = useCallback(() => {
        if (!webhookId) return
        setIsLoading(true)
        apiGetWebhookDeliveries(workspaceId, webhookId, {
            status,
            page,
            pageSize: PAGE_SIZE,
        })
            .then((res) => {
                setItems(res.data?.items ?? [])
                setTotalCount(res.data?.totalCount ?? 0)
            })
            .catch((error) =>
                showErrorToast(error, t('policy.webhooks.logLoadFailed')),
            )
            .finally(() => setIsLoading(false))
    }, [workspaceId, webhookId, status, page, t])

    useEffect(() => {
        setPage(1)
        setStatus(undefined)
        setDetail(null)
    }, [webhookId])

    useEffect(() => {
        load()
    }, [load])

    const onOpenDetail = async (delivery: WebhookDeliverySummary) => {
        if (!webhookId) return
        setIsLoadingDetail(true)
        try {
            const res = await apiGetWebhookDelivery(
                workspaceId,
                webhookId,
                delivery.id,
            )
            setDetail(res.data ?? null)
        } catch (error) {
            showErrorToast(error, t('policy.webhooks.logLoadFailed'))
        } finally {
            setIsLoadingDetail(false)
        }
    }

    return {
        items,
        totalCount,
        page,
        pageSize: PAGE_SIZE,
        status,
        isLoading,
        detail,
        isLoadingDetail,
        onChangeStatus: (next) => {
            setStatus(next)
            setPage(1)
        },
        onChangePage: setPage,
        onOpenDetail,
        onCloseDetail: () => setDetail(null),
        onRefresh: load,
    }
}
