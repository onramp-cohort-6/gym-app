import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Input from '@/kit/ui/Input'
import type { WorkspaceSuspensionDialogProps } from '../../interfaces'

const WorkspaceSuspensionDialog = ({
    workspace,
    mode,
    busy,
    onClose,
    onConfirm,
}: WorkspaceSuspensionDialogProps) => {
    const { t } = useTranslation()
    const [reason, setReason] = useState('')

    useEffect(() => {
        if (workspace) setReason('')
    }, [workspace])

    const suspending = mode === 'suspend'

    return (
        <ConfirmDialog
            isOpen={workspace !== null}
            type={suspending ? 'danger' : 'success'}
            title={t(
                suspending
                    ? 'workspaceSuspension.suspendTitle'
                    : 'workspaceSuspension.reactivateTitle',
            )}
            confirmButtonProps={{ loading: busy, disabled: busy }}
            onClose={onClose}
            onRequestClose={onClose}
            onCancel={onClose}
            onConfirm={() => onConfirm(reason)}
        >
            <p>
                {t(
                    suspending
                        ? 'workspaceSuspension.suspendBody'
                        : 'workspaceSuspension.reactivateBody',
                    { name: workspace?.name ?? '' },
                )}
            </p>
            {suspending && (
                <div className="mt-4">
                    <label className="form-label mb-2">
                        {t('workspaceSuspension.reasonLabel')}
                    </label>
                    <Input
                        textArea
                        rows={3}
                        maxLength={500}
                        value={reason}
                        placeholder={t('workspaceSuspension.reasonPlaceholder')}
                        onChange={(e) => setReason(e.target.value)}
                    />
                </div>
            )}
        </ConfirmDialog>
    )
}

export default WorkspaceSuspensionDialog
