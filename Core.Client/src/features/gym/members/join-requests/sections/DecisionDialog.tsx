import { useTranslation } from 'react-i18next'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Input from '@/kit/ui/Input'
import type { DecisionDialogProps } from '../interfaces'

const REASON_ID = 'join-request-reason'

const DecisionDialog = ({
    decision,
    isConfirmOpen,
    isSaving,
    reason,
    setReason,
    close,
    confirm,
}: DecisionDialogProps) => {
    const { t } = useTranslation()
    const kind = decision?.kind ?? 'approve'
    const isReject = kind === 'reject'
    const texts = `gym.joinRequests.${kind}`

    return (
        <ConfirmDialog
            isOpen={isConfirmOpen}
            type={isReject || kind === 'block' ? 'danger' : 'info'}
            title={t(`${texts}.title`)}
            confirmText={t(`${texts}.action`)}
            cancelText={t('gym.joinRequests.back')}
            confirmButtonProps={{ loading: isSaving, disabled: isSaving }}
            cancelButtonProps={{ disabled: isSaving }}
            onClose={close}
            onCancel={close}
            onConfirm={confirm}
        >
            <p>
                {t(`${texts}.message`, { name: decision?.request.displayName })}
            </p>
            {isReject && (
                <div className="mt-4">
                    <label className="form-label mb-2" htmlFor={REASON_ID}>
                        {t('gym.joinRequests.reason')}
                    </label>
                    <Input
                        textArea
                        id={REASON_ID}
                        rows={3}
                        maxLength={200}
                        disabled={isSaving}
                        value={reason}
                        onChange={(event) => setReason(event.target.value)}
                    />
                </div>
            )}
        </ConfirmDialog>
    )
}

export default DecisionDialog
