import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import { FormItem } from '@/kit/ui/Form'
import Input from '@/kit/ui/Input'
import type { ReplyFormProps } from '../../interfaces'

/** The reply to an open escalation. Nothing is sent until Answer is pressed. */
const ReplyForm = ({
    reply,
    setReply,
    reason,
    setReason,
    isConfirmingClose,
    setConfirmingClose,
    pending,
    answer,
    close,
    hasDraft,
}: ReplyFormProps) => {
    const { t } = useTranslation()
    const isBusy = pending !== null

    return (
        <section>
            <FormItem
                asterisk
                label={t('gym.escalations.reply')}
                htmlFor="escalation-reply"
                extra={
                    hasDraft ? (
                        <span className="ms-2 text-xs">
                            {t('gym.escalations.draftHint')}
                        </span>
                    ) : null
                }
            >
                <Input
                    textArea
                    id="escalation-reply"
                    dir="auto"
                    rows={6}
                    disabled={isBusy}
                    value={reply}
                    onChange={(event) => setReply(event.target.value)}
                />
            </FormItem>
            <div className="flex justify-end">
                <Button
                    type="button"
                    variant="solid"
                    loading={pending === 'answer'}
                    disabled={isBusy || !reply.trim()}
                    onClick={() => void answer()}
                >
                    {t('gym.escalations.answer')}
                </Button>
            </div>

            <div className="mt-6 border-t border-gray-200 pt-4 dark:border-gray-700">
                {isConfirmingClose ? (
                    <>
                        <FormItem
                            label={t('gym.escalations.closeReason')}
                            htmlFor="escalation-reason"
                        >
                            <Input
                                id="escalation-reason"
                                dir="auto"
                                disabled={isBusy}
                                value={reason}
                                onChange={(event) =>
                                    setReason(event.target.value)
                                }
                            />
                        </FormItem>
                        <p className="mb-3 text-xs">
                            {t('gym.escalations.closeWarning')}
                        </p>
                        <div className="flex justify-end gap-2">
                            <Button
                                type="button"
                                size="sm"
                                disabled={isBusy}
                                onClick={() => setConfirmingClose(false)}
                            >
                                {t('gym.escalations.keepOpen')}
                            </Button>
                            <Button
                                type="button"
                                size="sm"
                                loading={pending === 'close'}
                                disabled={isBusy}
                                onClick={() => void close()}
                            >
                                {t('gym.escalations.confirmClose')}
                            </Button>
                        </div>
                    </>
                ) : (
                    <Button
                        type="button"
                        size="sm"
                        disabled={isBusy}
                        onClick={() => setConfirmingClose(true)}
                    >
                        {t('gym.escalations.closeWithoutAnswer')}
                    </Button>
                )}
            </div>
        </section>
    )
}

export default ReplyForm
