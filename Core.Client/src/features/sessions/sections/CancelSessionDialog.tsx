import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import Checkbox from '@/kit/ui/Checkbox'
import Input from '@/kit/ui/Input'
import Radio from '@/kit/ui/Radio'
import type { CancelSessionDialogProps } from '../interfaces'

const CancelSessionDialog = ({
    isOpen,
    hasSeries,
    isCancelling,
    onConfirm,
    onClose,
}: CancelSessionDialogProps) => {
    const { t } = useTranslation()
    const [wholeSeries, setWholeSeries] = useState(false)
    const [notifyMembers, setNotifyMembers] = useState(true)
    const [reason, setReason] = useState('')

    return (
        <ConfirmDialog
            isOpen={isOpen}
            type="danger"
            title={t('gymSessions.cancelTitle')}
            cancelText={t('gymSessions.keep')}
            confirmText={t('gymSessions.cancelSession')}
            closable={!isCancelling}
            cancelButtonProps={{ disabled: isCancelling }}
            confirmButtonProps={{ loading: isCancelling }}
            onClose={onClose}
            onRequestClose={onClose}
            onCancel={onClose}
            onConfirm={() =>
                void onConfirm({ wholeSeries, notifyMembers, reason })
            }
        >
            <p className="mb-3">{t('gymSessions.cancelMessage')}</p>
            {hasSeries && (
                <Radio.Group
                    vertical
                    className="mb-3"
                    value={wholeSeries}
                    onChange={(value: boolean) => setWholeSeries(value)}
                >
                    <Radio value={false}>{t('gymSessions.scopeOne')}</Radio>
                    <Radio value={true}>{t('gymSessions.scopeSeries')}</Radio>
                </Radio.Group>
            )}
            <Checkbox
                className="mb-3"
                checked={notifyMembers}
                onChange={setNotifyMembers}
            >
                {t('gymSessions.notify')}
            </Checkbox>
            <Input
                maxLength={500}
                placeholder={t('gymSessions.reason')}
                value={reason}
                onChange={(event) => setReason(event.target.value)}
            />
        </ConfirmDialog>
    )
}

export default CancelSessionDialog
