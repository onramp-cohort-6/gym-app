import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Dialog from '@/kit/ui/Dialog'
import Input from '@/kit/ui/Input'
import type { HideDialogProps } from '../../interfaces'

/** `ModerationAction.NoteMaxLength` on the server. */
const REASON_MAX_LENGTH = 1000

/** Asks for the reason before a message is removed. */
const HideDialog = ({
    isOpen,
    message,
    reason,
    isSaving,
    onReasonChange,
    onCancel,
    onConfirm,
}: HideDialogProps) => {
    const { t } = useTranslation()

    return (
        <Dialog isOpen={isOpen} onClose={onCancel} onRequestClose={onCancel}>
            <h5 className="mb-2">{t('gym.generalChat.removeTitle')}</h5>
            <p className="mb-4 text-sm">{t('gym.generalChat.removeMessage')}</p>
            {message && (
                <blockquote
                    className="mb-4 max-h-32 overflow-y-auto whitespace-pre-wrap break-words border-s-4 border-gray-200 ps-3 text-sm dark:border-gray-600"
                    dir="auto"
                >
                    {message.body}
                </blockquote>
            )}
            <label
                htmlFor="hide-reason"
                className="mb-1 block text-sm font-semibold"
            >
                {t('gym.generalChat.reason')}
            </label>
            <Input
                textArea
                id="hide-reason"
                rows={3}
                dir="auto"
                maxLength={REASON_MAX_LENGTH}
                value={reason}
                disabled={isSaving}
                onChange={(e) => onReasonChange(e.target.value)}
            />
            <div className="mt-6 flex justify-end gap-2">
                <Button disabled={isSaving} onClick={onCancel}>
                    {t('gym.generalChat.cancel')}
                </Button>
                <Button
                    variant="solid"
                    loading={isSaving}
                    disabled={isSaving || !reason.trim()}
                    onClick={onConfirm}
                >
                    {t('gym.generalChat.remove')}
                </Button>
            </div>
        </Dialog>
    )
}

export default HideDialog
