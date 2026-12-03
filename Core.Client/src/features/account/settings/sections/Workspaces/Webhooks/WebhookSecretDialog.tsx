import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { PiCopyDuotone } from 'react-icons/pi'
import type { WebhookSecretDialogProps } from './interfaces'

/** Shows the signing secret of a just-created or just-rotated endpoint — the only time it is ever visible. */
const WebhookSecretDialog = ({ secret, onClose }: WebhookSecretDialogProps) => {
    const { t } = useTranslation()
    const [copied, setCopied] = useState(false)

    const copy = async () => {
        if (!secret) return
        try {
            await navigator.clipboard.writeText(secret.secret)
            setCopied(true)
        } catch {
            setCopied(false)
        }
    }

    const close = () => {
        setCopied(false)
        onClose()
    }

    return (
        <Dialog
            isOpen={secret !== null}
            shouldCloseOnOverlayClick={false}
            onClose={close}
            onRequestClose={close}
        >
            <h5 className="mb-2">{t('policy.webhooks.secretTitle')}</h5>
            <p className="text-sm mb-1">{secret?.name}</p>
            <p className="text-sm text-amber-600 mb-3">
                {t('policy.webhooks.secretWarning')}
            </p>
            <div className="flex gap-2">
                <Input readOnly value={secret?.secret ?? ''} />
                <Button
                    variant="solid"
                    icon={<PiCopyDuotone />}
                    onClick={() => void copy()}
                >
                    {copied
                        ? t('policy.webhooks.copied')
                        : t('policy.webhooks.copy')}
                </Button>
            </div>
            <p className="text-xs text-gray-500 mt-3">
                {t('policy.webhooks.secretHelp')}
            </p>
            <div className="text-right mt-4">
                <Button variant="default" onClick={close}>
                    {t('policy.webhooks.done')}
                </Button>
            </div>
        </Dialog>
    )
}

export default WebhookSecretDialog
