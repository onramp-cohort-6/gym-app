import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Dialog from '@/kit/ui/Dialog'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Checkbox from '@/kit/ui/Checkbox'
import { FormItem } from '@/kit/ui/Form'
import type { WebhookFormDialogProps } from './interfaces'

/** Create / edit form of one webhook endpoint: name, HTTPS URL and the event types it subscribes to. */
const WebhookFormDialog = ({
    target,
    eventTypes,
    isSaving,
    onClose,
    onSubmit,
}: WebhookFormDialogProps) => {
    const { t } = useTranslation()
    const [name, setName] = useState('')
    const [url, setUrl] = useState('')
    const [selected, setSelected] = useState<string[]>([])

    useEffect(() => {
        if (target === null) return
        if (target === 'new') {
            setName('')
            setUrl('')
            setSelected([])
        } else {
            setName(target.name)
            setUrl(target.url)
            setSelected(target.eventTypes)
        }
    }, [target])

    const toggle = (key: string, checked: boolean) =>
        setSelected((prev) =>
            checked ? [...prev, key] : prev.filter((k) => k !== key),
        )

    const canSave =
        name.trim() !== '' && url.trim() !== '' && selected.length > 0

    return (
        <Dialog
            isOpen={target !== null}
            onClose={onClose}
            onRequestClose={onClose}
        >
            <h5 className="mb-4">
                {target === 'new'
                    ? t('policy.webhooks.createTitle')
                    : t('policy.webhooks.editTitle')}
            </h5>
            <FormItem label={t('policy.webhooks.name')}>
                <Input
                    value={name}
                    maxLength={100}
                    onChange={(e) => setName(e.target.value)}
                />
            </FormItem>
            <FormItem label={t('policy.webhooks.url')}>
                <Input
                    value={url}
                    placeholder="https://example.com/hooks/starter"
                    onChange={(e) => setUrl(e.target.value)}
                />
            </FormItem>
            <p className="font-medium mb-2 text-sm">
                {t('policy.webhooks.events')}
            </p>
            <ul className="flex flex-col gap-2 max-h-56 overflow-y-auto mb-4">
                {eventTypes.map((event) => (
                    <li key={event.key}>
                        <Checkbox
                            checked={selected.includes(event.key)}
                            onChange={(checked) => toggle(event.key, checked)}
                        >
                            <span className="text-sm">
                                <span className="font-mono">{event.key}</span>
                                <span className="text-gray-500">
                                    {' — '}
                                    {event.title}
                                </span>
                            </span>
                        </Checkbox>
                    </li>
                ))}
            </ul>
            <div className="flex justify-end gap-2">
                <Button variant="default" onClick={onClose}>
                    {t('policy.webhooks.cancel')}
                </Button>
                <Button
                    variant="solid"
                    loading={isSaving}
                    disabled={!canSave}
                    onClick={() =>
                        void onSubmit({
                            name: name.trim(),
                            url: url.trim(),
                            eventTypes: selected,
                        })
                    }
                >
                    {t('policy.webhooks.save')}
                </Button>
            </div>
        </Dialog>
    )
}

export default WebhookFormDialog
