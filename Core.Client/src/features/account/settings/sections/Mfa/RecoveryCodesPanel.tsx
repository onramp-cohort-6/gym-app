import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import type { RecoveryCodesPanelProps } from '../../interfaces'

/**
 * Shown once, right after recovery codes are issued or regenerated. The codes live only in this
 * component's props (hook state) and are dropped when the user confirms they saved them.
 */
const RecoveryCodesPanel = ({ codes, onDismiss }: RecoveryCodesPanelProps) => {
    const { t } = useTranslation()
    const [copied, setCopied] = useState(false)

    const text = codes.join('\n')

    const handleCopy = async () => {
        try {
            await navigator.clipboard.writeText(text)
            setCopied(true)
        } catch {
            setCopied(false)
        }
    }

    const handleDownload = () => {
        const blob = new Blob([`${text}\n`], { type: 'text/plain' })
        const url = URL.createObjectURL(blob)
        const link = document.createElement('a')
        link.href = url
        link.download = 'recovery-codes.txt'
        link.click()
        URL.revokeObjectURL(url)
    }

    return (
        <AdaptiveCard>
            <Alert
                showIcon
                type="warning"
                title={t('policy.mfaSetup.recovery.saveTitle')}
            >
                <p className="mb-3">{t('policy.mfaSetup.recovery.saveBody')}</p>
                <div className="grid grid-cols-2 gap-2 font-mono text-sm bg-gray-50 dark:bg-gray-800 rounded-lg p-3">
                    {codes.map((code) => (
                        <span key={code}>{code}</span>
                    ))}
                </div>
                <div className="flex flex-wrap gap-2 mt-3">
                    <Button size="sm" variant="default" onClick={handleCopy}>
                        {copied
                            ? t('policy.mfaSetup.recovery.copied')
                            : t('policy.mfaSetup.recovery.copy')}
                    </Button>
                    <Button
                        size="sm"
                        variant="default"
                        onClick={handleDownload}
                    >
                        {t('policy.mfaSetup.recovery.download')}
                    </Button>
                    <Button size="sm" variant="solid" onClick={onDismiss}>
                        {t('policy.mfaSetup.recovery.saved')}
                    </Button>
                </div>
            </Alert>
        </AdaptiveCard>
    )
}

export default RecoveryCodesPanel
