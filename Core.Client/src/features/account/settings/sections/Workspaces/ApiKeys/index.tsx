import { useTranslation } from 'react-i18next'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import Checkbox from '@/kit/ui/Checkbox'
import Dialog from '@/kit/ui/Dialog'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import Spinner from '@/kit/ui/Spinner'
import Tag from '@/kit/ui/Tag'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import PagedFooter from '@/components/PagedFooter'
import { FormItem } from '@/kit/ui/Form'
import { formatApiDate } from '@/utils/parseApiDate'
import { PiCopyDuotone, PiKeyDuotone, PiProhibitDuotone } from 'react-icons/pi'
import useApiKeys from './hooks'
import type { ApiKeyExpiryOption, ApiKeysProps } from './interfaces'

/**
 * Phase 13 — API keys of the session workspace: list, create (the secret is shown once, with copy) and revoke
 * (behind a confirmation). Rendered for workspace admins only; the backend enforces it.
 */
const ApiKeys = (props: ApiKeysProps) => {
    const { t } = useTranslation()
    const state = useApiKeys(props)

    const expiryOptions: ApiKeyExpiryOption[] = [
        { value: null, label: t('policy.apiKeys.never') },
        { value: 30, label: t('policy.apiKeys.days', { count: 30 }) },
        { value: 90, label: t('policy.apiKeys.days', { count: 90 }) },
        { value: 365, label: t('policy.apiKeys.days', { count: 365 }) },
    ]

    return (
        <div>
            <div className="flex items-center justify-between mb-2">
                <p className="font-medium">{t('policy.apiKeys.title')}</p>
                <Button
                    size="sm"
                    variant="default"
                    icon={<PiKeyDuotone />}
                    onClick={state.onOpenCreate}
                >
                    {t('policy.apiKeys.create')}
                </Button>
            </div>

            {state.isLoading && state.keys.length === 0 ? (
                <div className="flex justify-center py-4">
                    <Spinner size={22} />
                </div>
            ) : state.keys.length === 0 ? (
                <p className="text-sm text-gray-500">
                    {t('policy.apiKeys.empty')}
                </p>
            ) : (
                <ul className="flex flex-col gap-2">
                    {state.keys.map((key) => (
                        <li
                            key={key.id}
                            className="flex items-center justify-between gap-2 p-2 rounded-lg border border-gray-200 dark:border-gray-600"
                        >
                            <div className="min-w-0">
                                <p className="text-sm font-medium truncate">
                                    {key.name}{' '}
                                    <code className="text-xs text-gray-500">
                                        {key.prefix}…
                                    </code>
                                </p>
                                <p className="text-xs text-gray-500 truncate">
                                    {key.scopes.join(', ')}
                                </p>
                                <p className="text-xs text-gray-500 truncate">
                                    {key.lastUsedAt
                                        ? t('policy.apiKeys.lastUsed', {
                                              date: formatApiDate(
                                                  key.lastUsedAt,
                                              ),
                                          })
                                        : t('policy.apiKeys.neverUsed')}
                                    {' · '}
                                    {key.expiresAt
                                        ? t('policy.apiKeys.expires', {
                                              date: formatApiDate(
                                                  key.expiresAt,
                                              ),
                                          })
                                        : t('policy.apiKeys.noExpiry')}
                                </p>
                                <Tag className="text-xs mt-1">
                                    {t(`policy.apiKeys.status${key.status}`)}
                                </Tag>
                            </div>
                            {key.status !== 'Revoked' && (
                                <Button
                                    size="sm"
                                    variant="plain"
                                    title={t('policy.apiKeys.revoke')}
                                    icon={<PiProhibitDuotone />}
                                    disabled={state.busyIds.has(key.id)}
                                    onClick={() => state.onAskRevoke(key)}
                                />
                            )}
                        </li>
                    ))}
                </ul>
            )}
            <PagedFooter
                page={state.page}
                pageSize={state.pageSize}
                totalCount={state.totalCount}
                onPageChange={state.onPageChange}
            />

            <Dialog
                isOpen={state.isCreateOpen}
                width={480}
                shouldCloseOnOverlayClick={state.created === null}
                onClose={state.onCloseCreate}
            >
                {state.created ? (
                    <div className="flex flex-col gap-4">
                        <h5 className="text-lg font-semibold">
                            {t('policy.apiKeys.createdTitle')}
                        </h5>
                        <Alert showIcon type="warning">
                            {t('policy.apiKeys.showOnce')}
                        </Alert>
                        <div className="flex gap-2">
                            <Input
                                readOnly
                                value={state.created.key}
                                onFocus={(e) => e.target.select()}
                            />
                            <Button
                                variant="default"
                                icon={<PiCopyDuotone />}
                                onClick={() => void state.onCopyKey()}
                            >
                                {t('policy.apiKeys.copy')}
                            </Button>
                        </div>
                        <div className="flex justify-end">
                            <Button
                                variant="solid"
                                onClick={state.onCloseCreate}
                            >
                                {t('policy.apiKeys.done')}
                            </Button>
                        </div>
                    </div>
                ) : (
                    <div className="flex flex-col gap-4">
                        <h5 className="text-lg font-semibold">
                            {t('policy.apiKeys.create')}
                        </h5>
                        <FormItem label={t('policy.apiKeys.name')}>
                            <Input
                                maxLength={100}
                                value={state.name}
                                onChange={(e) =>
                                    state.onNameChange(e.target.value)
                                }
                            />
                        </FormItem>
                        <FormItem label={t('policy.apiKeys.scopes')}>
                            <div className="flex flex-col gap-2">
                                {state.scopes.map((scope) => (
                                    <Checkbox
                                        key={scope.name}
                                        disabled={!scope.canGrant}
                                        checked={state.selectedScopes.includes(
                                            scope.name,
                                        )}
                                        onChange={(checked) =>
                                            state.onToggleScope(
                                                scope.name,
                                                checked,
                                            )
                                        }
                                    >
                                        {scope.name}
                                        <span className="text-xs text-gray-500">
                                            {' — '}
                                            {scope.description}
                                        </span>
                                    </Checkbox>
                                ))}
                            </div>
                        </FormItem>
                        <FormItem label={t('policy.apiKeys.expiry')}>
                            <Select
                                options={expiryOptions}
                                value={
                                    expiryOptions.find(
                                        (o) => o.value === state.expiryDays,
                                    ) ?? null
                                }
                                onChange={(opt) =>
                                    state.onExpiryChange(
                                        (opt as ApiKeyExpiryOption | null)
                                            ?.value ?? null,
                                    )
                                }
                            />
                        </FormItem>
                        <div className="flex justify-end gap-2">
                            <Button
                                variant="default"
                                disabled={state.isCreating}
                                onClick={state.onCloseCreate}
                            >
                                {t('policy.apiKeys.cancel')}
                            </Button>
                            <Button
                                variant="solid"
                                loading={state.isCreating}
                                disabled={
                                    !state.name.trim() ||
                                    state.selectedScopes.length === 0
                                }
                                onClick={() => void state.onCreate()}
                            >
                                {t('policy.apiKeys.createAction')}
                            </Button>
                        </div>
                    </div>
                )}
            </Dialog>

            <ConfirmDialog
                isOpen={state.revokeTarget !== null}
                type="danger"
                title={t('policy.apiKeys.revokeConfirmTitle')}
                confirmText={t('policy.apiKeys.revoke')}
                cancelText={t('policy.apiKeys.cancel')}
                onClose={state.onCancelRevoke}
                onCancel={state.onCancelRevoke}
                onConfirm={() => void state.onConfirmRevoke()}
            >
                <p>
                    {t('policy.apiKeys.revokeConfirmBody', {
                        name: state.revokeTarget?.name ?? '',
                    })}
                </p>
            </ConfirmDialog>
        </div>
    )
}

export default ApiKeys
