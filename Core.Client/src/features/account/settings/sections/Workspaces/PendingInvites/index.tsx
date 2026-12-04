import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Spinner from '@/kit/ui/Spinner'
import Tag from '@/kit/ui/Tag'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import PagedFooter from '@/components/PagedFooter'
import { formatApiDate } from '@/utils/parseApiDate'
import { PiPaperPlaneTiltDuotone, PiProhibitDuotone } from 'react-icons/pi'
import usePendingInvites from './hooks'
import type { PendingInvitesProps } from './interfaces'

/**
 * Phase 12 — the workspace's open invitations (pending or expired) with resend and revoke (revoke asks for
 * confirmation). Renders nothing while there are none, so a workspace that never invites stays uncluttered.
 */
const PendingInvites = (props: PendingInvitesProps) => {
    const { t } = useTranslation()
    const state = usePendingInvites(props)

    if (state.isLoading && state.invites.length === 0) {
        return (
            <div className="flex justify-center py-4">
                <Spinner size={22} />
            </div>
        )
    }

    if (state.invites.length === 0) return null

    return (
        <div>
            <p className="font-medium mb-2">{t('policy.invites.title')}</p>
            <ul className="flex flex-col gap-2">
                {state.invites.map((invite) => {
                    const isExpired = invite.status === 'Expired'
                    const busy = state.busyIds.has(invite.id)
                    return (
                        <li
                            key={invite.id}
                            className="flex items-center justify-between gap-2 p-2 rounded-lg border border-gray-200 dark:border-gray-600"
                        >
                            <div className="min-w-0">
                                <p className="text-sm font-medium truncate">
                                    {invite.email}
                                </p>
                                <p className="text-xs text-gray-500 truncate">
                                    {invite.roleName}
                                    {' · '}
                                    {isExpired
                                        ? t('policy.invites.expiredOn', {
                                              date: formatApiDate(
                                                  invite.expiresAt,
                                              ),
                                          })
                                        : t('policy.invites.expiresOn', {
                                              date: formatApiDate(
                                                  invite.expiresAt,
                                              ),
                                          })}
                                </p>
                                <Tag className="text-xs mt-1">
                                    {isExpired
                                        ? t('policy.invites.statusExpired')
                                        : t('policy.invites.statusPending')}
                                </Tag>
                            </div>
                            <div className="flex items-center gap-1 shrink-0">
                                <Button
                                    size="sm"
                                    variant="plain"
                                    title={t('policy.invites.resend')}
                                    icon={<PiPaperPlaneTiltDuotone />}
                                    disabled={busy}
                                    onClick={() => void state.onResend(invite)}
                                />
                                <Button
                                    size="sm"
                                    variant="plain"
                                    title={t('policy.invites.revoke')}
                                    icon={<PiProhibitDuotone />}
                                    disabled={busy}
                                    onClick={() => state.onAskRevoke(invite)}
                                />
                            </div>
                        </li>
                    )
                })}
            </ul>
            <PagedFooter
                page={state.page}
                pageSize={state.pageSize}
                totalCount={state.totalCount}
                onPageChange={state.onPageChange}
            />

            <ConfirmDialog
                isOpen={state.revokeTarget !== null}
                type="danger"
                title={t('policy.invites.revokeConfirmTitle')}
                confirmText={t('policy.invites.revoke')}
                cancelText={t('policy.invites.cancel')}
                onClose={state.onCancelRevoke}
                onCancel={state.onCancelRevoke}
                onConfirm={() => void state.onConfirmRevoke()}
            >
                <p>
                    {t('policy.invites.revokeConfirmBody', {
                        email: state.revokeTarget?.email ?? '',
                    })}
                </p>
            </ConfirmDialog>
        </div>
    )
}

export default PendingInvites
