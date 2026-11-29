import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Dialog from '@/kit/ui/Dialog'
import Alert from '@/kit/ui/Alert'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import PasswordInput from '@/kit/shared/PasswordInput'
import { Input } from '@/kit/ui/Input'
import { tokenProvider } from '@/core'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { apiRevokeAllSessions } from '@/infrastructure/api/platformApi'

/** Emergency: signs every user out. The caller gets a fresh token and stays signed in. */
const RevokeAllSection = () => {
    const { t } = useTranslation()
    const [open, setOpen] = useState(false)
    const [password, setPassword] = useState('')
    const [code, setCode] = useState('')
    const [isSubmitting, setSubmitting] = useState(false)

    const close = () => {
        setOpen(false)
        setPassword('')
        setCode('')
    }

    const submit = async () => {
        setSubmitting(true)
        try {
            const res = await apiRevokeAllSessions({
                password,
                code: code.trim() || undefined,
            })
            if (res.data?.accessToken)
                tokenProvider.setToken(res.data.accessToken)
            toast.push(
                <Notification
                    title={t('platform.revokeAll.done')}
                    type="success"
                />,
            )
            close()
        } catch (err) {
            showApiErrorToast(err, t('platform.revokeAll.failed'))
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-red-200 p-4 dark:border-red-500/30">
            <div className="min-w-0 flex-1">
                <div className="font-semibold">
                    {t('platform.revokeAll.title')}
                </div>
                <div className="mt-1 text-sm">
                    {t('platform.revokeAll.subtitle')}
                </div>
            </div>
            <Button variant="solid" onClick={() => setOpen(true)}>
                {t('platform.revokeAll.button')}
            </Button>

            <Dialog isOpen={open} onClose={close} onRequestClose={close}>
                <h5 className="mb-2">{t('platform.revokeAll.dialogTitle')}</h5>
                <Alert className="mb-3" type="warning">
                    {t('platform.revokeAll.warning')}
                </Alert>
                <label className="mb-1 block text-sm font-semibold">
                    {t('platform.revokeAll.password')}
                </label>
                <PasswordInput
                    value={password}
                    autoComplete="current-password"
                    onChange={(e) => setPassword(e.target.value)}
                />
                <label className="mb-1 mt-3 block text-sm font-semibold">
                    {t('platform.revokeAll.code')}
                </label>
                <Input
                    value={code}
                    autoComplete="one-time-code"
                    placeholder={t('platform.revokeAll.codeHint')}
                    onChange={(e) => setCode(e.target.value)}
                />
                <div className="mt-4 flex justify-end gap-2">
                    <Button onClick={close}>
                        {t('platform.revokeAll.cancel')}
                    </Button>
                    <Button
                        variant="solid"
                        loading={isSubmitting}
                        disabled={!password}
                        onClick={submit}
                    >
                        {t('platform.revokeAll.confirm')}
                    </Button>
                </div>
            </Dialog>
        </div>
    )
}

export default RevokeAllSection
