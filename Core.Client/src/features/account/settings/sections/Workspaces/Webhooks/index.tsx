import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Spinner from '@/kit/ui/Spinner'
import Tag from '@/kit/ui/Tag'
import Switcher from '@/kit/ui/Switcher'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import { formatApiDateTime } from '@/utils/parseApiDate'
import {
    PiKeyDuotone,
    PiListMagnifyingGlassDuotone,
    PiPaperPlaneTiltDuotone,
    PiPencilSimpleDuotone,
    PiPlusDuotone,
    PiTrashDuotone,
} from 'react-icons/pi'
import useWebhooks from './hooks'
import WebhookFormDialog from './WebhookFormDialog'
import WebhookSecretDialog from './WebhookSecretDialog'
import WebhookDeliveryLog from './WebhookDeliveryLog'
import type { WebhooksProps } from './interfaces'

/**
 * Phase 14 — outbound webhook endpoints of the workspace for its admins: create (secret shown once), edit,
 * enable/disable, send a test event, rotate the secret, delete, and the delivery log of each endpoint.
 */
const Webhooks = (props: WebhooksProps) => {
    const { t } = useTranslation()
    const state = useWebhooks(props)

    return (
        <div>
            <div className="flex items-center justify-between mb-2">
                <p className="font-medium">{t('policy.webhooks.title')}</p>
                <Button
                    size="xs"
                    variant="plain"
                    icon={<PiPlusDuotone />}
                    onClick={state.onOpenCreate}
                >
                    {t('policy.webhooks.add')}
                </Button>
            </div>
            <p className="text-xs text-gray-500 mb-2">
                {t('policy.webhooks.description')}
            </p>

            {state.isLoading && state.webhooks.length === 0 ? (
                <div className="flex justify-center py-4">
                    <Spinner size={22} />
                </div>
            ) : state.webhooks.length === 0 ? (
                <p className="text-sm text-gray-500">
                    {t('policy.webhooks.empty')}
                </p>
            ) : (
                <ul className="flex flex-col gap-2">
                    {state.webhooks.map((webhook) => {
                        const busy = state.busyIds.has(webhook.id)
                        return (
                            <li
                                key={webhook.id}
                                className="p-2 rounded-lg border border-gray-200 dark:border-gray-600"
                            >
                                <div className="flex items-center justify-between gap-2">
                                    <div className="min-w-0">
                                        <p className="text-sm font-medium truncate">
                                            {webhook.name}
                                        </p>
                                        <p className="text-xs text-gray-500 truncate">
                                            {webhook.url}
                                        </p>
                                    </div>
                                    <Switcher
                                        checked={webhook.isEnabled}
                                        disabled={busy}
                                        onChange={() =>
                                            void state.onToggleEnabled(webhook)
                                        }
                                    />
                                </div>
                                <p className="text-xs text-gray-500 mt-1">
                                    {t('policy.webhooks.eventCount', {
                                        count: webhook.eventTypes.length,
                                    })}
                                    {' · '}
                                    {webhook.lastDeliveryAt
                                        ? t('policy.webhooks.lastDelivery', {
                                              date: formatApiDateTime(
                                                  webhook.lastDeliveryAt,
                                              ),
                                          })
                                        : t('policy.webhooks.neverDelivered')}
                                    {' · '}
                                    {webhook.secretHint}
                                </p>
                                {!webhook.isEnabled &&
                                    webhook.disabledReason && (
                                        <Tag className="text-xs mt-1">
                                            {t('policy.webhooks.autoDisabled', {
                                                reason: webhook.disabledReason,
                                            })}
                                        </Tag>
                                    )}
                                <div className="flex items-center gap-1 mt-1">
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        title={t('policy.webhooks.edit')}
                                        icon={<PiPencilSimpleDuotone />}
                                        disabled={busy}
                                        onClick={() =>
                                            state.onOpenEdit(webhook)
                                        }
                                    />
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        title={t('policy.webhooks.sendTest')}
                                        icon={<PiPaperPlaneTiltDuotone />}
                                        loading={busy}
                                        onClick={() =>
                                            void state.onTest(webhook)
                                        }
                                    />
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        title={t('policy.webhooks.deliveries')}
                                        icon={<PiListMagnifyingGlassDuotone />}
                                        onClick={() => state.onOpenLog(webhook)}
                                    />
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        title={t('policy.webhooks.rotate')}
                                        icon={<PiKeyDuotone />}
                                        disabled={busy}
                                        onClick={() =>
                                            state.onAskRotate(webhook)
                                        }
                                    />
                                    <Button
                                        size="sm"
                                        variant="plain"
                                        title={t('policy.webhooks.delete')}
                                        icon={<PiTrashDuotone />}
                                        disabled={busy}
                                        onClick={() =>
                                            state.onAskDelete(webhook)
                                        }
                                    />
                                </div>
                            </li>
                        )
                    })}
                </ul>
            )}

            <WebhookFormDialog
                target={state.formTarget}
                eventTypes={state.eventTypes}
                isSaving={state.isSaving}
                onClose={state.onCloseForm}
                onSubmit={state.onSubmitForm}
            />
            <WebhookSecretDialog
                secret={state.revealedSecret}
                onClose={state.onCloseSecret}
            />
            <WebhookDeliveryLog
                workspaceId={props.workspaceId}
                webhook={state.logTarget}
                onClose={state.onCloseLog}
            />

            <ConfirmDialog
                isOpen={state.deleteTarget !== null}
                type="danger"
                title={t('policy.webhooks.deleteConfirmTitle')}
                confirmText={t('policy.webhooks.delete')}
                cancelText={t('policy.webhooks.cancel')}
                onClose={() => state.onAskDelete(null)}
                onCancel={() => state.onAskDelete(null)}
                onConfirm={() => void state.onConfirmDelete()}
            >
                <p>
                    {t('policy.webhooks.deleteConfirmBody', {
                        name: state.deleteTarget?.name ?? '',
                    })}
                </p>
            </ConfirmDialog>
            <ConfirmDialog
                isOpen={state.rotateTarget !== null}
                type="warning"
                title={t('policy.webhooks.rotateConfirmTitle')}
                confirmText={t('policy.webhooks.rotate')}
                cancelText={t('policy.webhooks.cancel')}
                onClose={() => state.onAskRotate(null)}
                onCancel={() => state.onAskRotate(null)}
                onConfirm={() => void state.onConfirmRotate()}
            >
                <p>
                    {t('policy.webhooks.rotateConfirmBody', {
                        name: state.rotateTarget?.name ?? '',
                    })}
                </p>
            </ConfirmDialog>
        </div>
    )
}

export default Webhooks
