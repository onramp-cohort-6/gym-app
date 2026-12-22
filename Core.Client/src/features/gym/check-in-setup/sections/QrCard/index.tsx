import { useTranslation } from 'react-i18next'
import { QRCodeSVG } from 'qrcode.react'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import LoadMessage from '../LoadMessage'
import type { QrCardProps } from '../../interfaces'

/** The check-in QR on screen, with print and replace. */
const QrCard = ({ qr, onPrint, onRotate, onRetry }: QrCardProps) => {
    const { t } = useTranslation()

    return (
        <Card>
            <h5>{t('gym.checkIn.qrTitle')}</h5>
            <p className="mt-1 mb-4 text-sm text-gray-500 dark:text-gray-400">
                {t('gym.checkIn.qrHint')}
            </p>
            {qr.status === 'ready' && qr.data ? (
                <>
                    <div className="inline-block rounded-lg bg-white p-2">
                        <QRCodeSVG
                            value={qr.data.qrToken}
                            size={220}
                            marginSize={2}
                            title={t('gym.checkIn.qrTitle')}
                        />
                    </div>
                    <div className="mt-4 flex flex-wrap gap-2">
                        <Button variant="solid" onClick={onPrint}>
                            {t('gym.checkIn.print')}
                        </Button>
                        <Button onClick={onRotate}>
                            {t('gym.checkIn.rotate')}
                        </Button>
                    </div>
                </>
            ) : (
                <LoadMessage status={qr.status} onRetry={onRetry} />
            )}
        </Card>
    )
}

export default QrCard
