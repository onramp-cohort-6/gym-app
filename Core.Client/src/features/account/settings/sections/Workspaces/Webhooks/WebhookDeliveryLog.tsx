import { useTranslation } from 'react-i18next'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import Spinner from '@/kit/ui/Spinner'
import Tag from '@/kit/ui/Tag'
import { formatApiDateTime } from '@/utils/parseApiDate'
import { PiArrowClockwiseDuotone } from 'react-icons/pi'
import useWebhookDeliveryLog from './hooks/useWebhookDeliveryLog'
import type { WebhookDeliveryStatus } from '@/infrastructure/api/webhookApi'
import type { WebhookDeliveryLogProps } from './interfaces'

const STATUSES: WebhookDeliveryStatus[] = ['Pending', 'Succeeded', 'DeadLetter']

/** Delivery log of one endpoint: paged list with a status filter and, per delivery, the attempts and payload. */
const WebhookDeliveryLog = (props: WebhookDeliveryLogProps) => {
    const { t } = useTranslation()
    const state = useWebhookDeliveryLog(props)
    const { webhook, onClose } = props
    const pageCount = Math.max(1, Math.ceil(state.totalCount / state.pageSize))

    return (
        <Dialog
            isOpen={webhook !== null}
            width={720}
            onClose={onClose}
            onRequestClose={onClose}
        >
            <div className="flex items-center justify-between mb-3">
                <h5>
                    {t('policy.webhooks.logTitle', {
                        name: webhook?.name ?? '',
                    })}
                </h5>
                <Button
                    size="sm"
                    variant="plain"
                    icon={<PiArrowClockwiseDuotone />}
                    title={t('policy.webhooks.refresh')}
                    onClick={state.onRefresh}
                />
            </div>

            {state.detail ? (
                <div className="flex flex-col gap-3">
                    <Button
                        size="xs"
                        variant="plain"
                        className="self-start"
                        onClick={state.onCloseDetail}
                    >
                        {t('policy.webhooks.back')}
                    </Button>
                    <p className="text-sm">
                        <span className="font-mono">
                            {state.detail.delivery.eventType}
                        </span>
                        {' · '}
                        {state.detail.delivery.status}
                    </p>
                    <p className="font-medium text-sm">
                        {t('policy.webhooks.attempts')}
                    </p>
                    {state.detail.attempts.length === 0 && (
                        <p className="text-sm text-gray-500">
                            {t('policy.webhooks.noAttempts')}
                        </p>
                    )}
                    <ul className="flex flex-col gap-2">
                        {state.detail.attempts.map((attempt) => (
                            <li
                                key={attempt.attemptNumber}
                                className="p-2 rounded-lg border border-gray-200 dark:border-gray-600 text-xs"
                            >
                                <p>
                                    #{attempt.attemptNumber}
                                    {' · '}
                                    {formatApiDateTime(attempt.attemptedAt)}
                                    {' · '}
                                    {attempt.statusCode ?? '—'}
                                    {' · '}
                                    {attempt.durationMs} ms
                                </p>
                                {attempt.error && (
                                    <p className="text-red-500">
                                        {attempt.error}
                                    </p>
                                )}
                                {attempt.responseSnippet && (
                                    <pre className="mt-1 whitespace-pre-wrap break-all text-gray-500">
                                        {attempt.responseSnippet}
                                    </pre>
                                )}
                            </li>
                        ))}
                    </ul>
                    <p className="font-medium text-sm">
                        {t('policy.webhooks.payload')}
                    </p>
                    <pre className="p-2 rounded-lg bg-gray-50 dark:bg-gray-700 text-xs max-h-56 overflow-auto whitespace-pre-wrap break-all">
                        {state.detail.payload}
                    </pre>
                </div>
            ) : (
                <>
                    <div className="flex gap-1 mb-3">
                        <Button
                            size="xs"
                            variant={state.status ? 'default' : 'solid'}
                            onClick={() => state.onChangeStatus(undefined)}
                        >
                            {t('policy.webhooks.filterAll')}
                        </Button>
                        {STATUSES.map((s) => (
                            <Button
                                key={s}
                                size="xs"
                                variant={
                                    state.status === s ? 'solid' : 'default'
                                }
                                onClick={() => state.onChangeStatus(s)}
                            >
                                {t(`policy.webhooks.status${s}`)}
                            </Button>
                        ))}
                    </div>
                    {state.isLoading || state.isLoadingDetail ? (
                        <div className="flex justify-center py-8">
                            <Spinner size={28} />
                        </div>
                    ) : state.items.length === 0 ? (
                        <p className="text-sm text-gray-500 py-6 text-center">
                            {t('policy.webhooks.noDeliveries')}
                        </p>
                    ) : (
                        <ul className="flex flex-col gap-2">
                            {state.items.map((delivery) => (
                                <li
                                    key={delivery.id}
                                    className="flex items-center justify-between gap-2 p-2 rounded-lg border border-gray-200 dark:border-gray-600"
                                >
                                    <div className="min-w-0 text-sm">
                                        <p className="font-mono truncate">
                                            {delivery.eventType}
                                            {delivery.isTest && (
                                                <Tag className="ml-2 text-xs">
                                                    {t('policy.webhooks.test')}
                                                </Tag>
                                            )}
                                        </p>
                                        <p className="text-xs text-gray-500 truncate">
                                            {formatApiDateTime(
                                                delivery.createdAt,
                                            )}
                                            {' · '}
                                            {t('policy.webhooks.attemptCount', {
                                                count: delivery.attemptCount,
                                            })}
                                            {delivery.lastStatusCode
                                                ? ` · HTTP ${delivery.lastStatusCode}`
                                                : ''}
                                            {delivery.lastError
                                                ? ` · ${delivery.lastError}`
                                                : ''}
                                        </p>
                                    </div>
                                    <div className="flex items-center gap-2 shrink-0">
                                        <Tag className="text-xs">
                                            {t(
                                                `policy.webhooks.status${delivery.status}`,
                                            )}
                                        </Tag>
                                        <Button
                                            size="xs"
                                            variant="plain"
                                            onClick={() =>
                                                void state.onOpenDetail(
                                                    delivery,
                                                )
                                            }
                                        >
                                            {t('policy.webhooks.details')}
                                        </Button>
                                    </div>
                                </li>
                            ))}
                        </ul>
                    )}
                    <div className="flex items-center justify-between mt-3">
                        <Button
                            size="xs"
                            variant="plain"
                            disabled={state.page <= 1}
                            onClick={() => state.onChangePage(state.page - 1)}
                        >
                            {t('policy.webhooks.prev')}
                        </Button>
                        <span className="text-xs text-gray-500">
                            {state.page} / {pageCount}
                        </span>
                        <Button
                            size="xs"
                            variant="plain"
                            disabled={state.page >= pageCount}
                            onClick={() => state.onChangePage(state.page + 1)}
                        >
                            {t('policy.webhooks.next')}
                        </Button>
                    </div>
                </>
            )}
        </Dialog>
    )
}

export default WebhookDeliveryLog
