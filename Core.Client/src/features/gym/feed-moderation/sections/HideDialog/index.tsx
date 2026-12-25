import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Dialog from '@/kit/ui/Dialog'
import Input from '@/kit/ui/Input'
import type { HideDialogProps } from '../../interfaces'

/** `ModerationAction.NoteMaxLength` on the server. */
const REASON_MAX_LENGTH = 1000

/** Asks for the reason before a post, reel, story or comment is hidden. */
const HideDialog = ({
    isOpen,
    item,
    reason,
    isSaving,
    setReason,
    cancel,
    confirm,
}: HideDialogProps) => {
    const { t } = useTranslation()

    return (
        <Dialog isOpen={isOpen} onClose={cancel} onRequestClose={cancel}>
            <h5 className="mb-2">{t('gym.feedModeration.hideTitle')}</h5>
            <p className="mb-4">{t('gym.feedModeration.hideMessage')}</p>
            {item?.preview && (
                <blockquote
                    className="mb-4 max-h-32 overflow-y-auto border-s-4 border-gray-200 ps-3 break-words whitespace-pre-wrap dark:border-gray-600"
                    dir="auto"
                >
                    {item.preview}
                </blockquote>
            )}
            <label
                htmlFor="hide-reason"
                className="heading-text mb-1 block font-semibold"
            >
                {t('gym.feedModeration.reason')}
            </label>
            <Input
                textArea
                id="hide-reason"
                rows={3}
                dir="auto"
                maxLength={REASON_MAX_LENGTH}
                value={reason}
                disabled={isSaving}
                onChange={(event) => setReason(event.target.value)}
            />
            <div className="mt-6 flex justify-end gap-2">
                <Button disabled={isSaving} onClick={cancel}>
                    {t('gym.feedModeration.cancel')}
                </Button>
                <Button
                    variant="solid"
                    loading={isSaving}
                    disabled={isSaving || !reason.trim()}
                    onClick={() => void confirm()}
                >
                    {t('gym.feedModeration.hide')}
                </Button>
            </div>
        </Dialog>
    )
}

export default HideDialog
