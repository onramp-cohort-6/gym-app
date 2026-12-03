import type {
    WebhookDeliveryDetail,
    WebhookDeliveryStatus,
    WebhookDeliverySummary,
    WebhookEndpoint,
    WebhookEventType,
} from '@/infrastructure/api/webhookApi'

export interface WebhooksProps {
    /** Workspace whose webhook endpoints are managed. */
    workspaceId: string
    /** Only load while the surrounding drawer is open. */
    open: boolean
}

/** Values of the create / edit form. */
export interface WebhookFormValues {
    name: string
    url: string
    eventTypes: string[]
}

export interface WebhooksState {
    webhooks: WebhookEndpoint[]
    eventTypes: WebhookEventType[]
    isLoading: boolean
    /** Webhook ids with an action in flight. */
    busyIds: Set<string>
    /** Form dialog: `'new'` to create, an endpoint to edit, null when closed. */
    formTarget: WebhookEndpoint | 'new' | null
    isSaving: boolean
    /** The plain secret of a just-created or just-rotated endpoint — shown once, then dropped. */
    revealedSecret: { name: string; secret: string } | null
    deleteTarget: WebhookEndpoint | null
    rotateTarget: WebhookEndpoint | null
    /** Endpoint whose delivery log is open. */
    logTarget: WebhookEndpoint | null
    onOpenCreate: () => void
    onOpenEdit: (webhook: WebhookEndpoint) => void
    onCloseForm: () => void
    onSubmitForm: (values: WebhookFormValues) => Promise<void>
    onToggleEnabled: (webhook: WebhookEndpoint) => Promise<void>
    onTest: (webhook: WebhookEndpoint) => Promise<void>
    onAskDelete: (webhook: WebhookEndpoint | null) => void
    onConfirmDelete: () => Promise<void>
    onAskRotate: (webhook: WebhookEndpoint | null) => void
    onConfirmRotate: () => Promise<void>
    onCloseSecret: () => void
    onOpenLog: (webhook: WebhookEndpoint) => void
    onCloseLog: () => void
}

export interface WebhookFormDialogProps {
    target: WebhookEndpoint | 'new' | null
    eventTypes: WebhookEventType[]
    isSaving: boolean
    onClose: () => void
    onSubmit: (values: WebhookFormValues) => Promise<void>
}

export interface WebhookSecretDialogProps {
    secret: { name: string; secret: string } | null
    onClose: () => void
}

export interface WebhookDeliveryLogProps {
    workspaceId: string
    webhook: WebhookEndpoint | null
    onClose: () => void
}

export interface WebhookDeliveryLogState {
    items: WebhookDeliverySummary[]
    totalCount: number
    page: number
    pageSize: number
    status: WebhookDeliveryStatus | undefined
    isLoading: boolean
    detail: WebhookDeliveryDetail | null
    isLoadingDetail: boolean
    onChangeStatus: (status: WebhookDeliveryStatus | undefined) => void
    onChangePage: (page: number) => void
    onOpenDetail: (delivery: WebhookDeliverySummary) => Promise<void>
    onCloseDetail: () => void
    onRefresh: () => void
}
