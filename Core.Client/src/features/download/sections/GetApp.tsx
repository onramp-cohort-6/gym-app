import { useTranslation } from 'react-i18next'
import { QRCodeSVG } from 'qrcode.react'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import type { GetAppSectionProps } from '../interfaces'

const STEPS = ['download', 'open', 'allow', 'install'] as const

const GetApp = ({ apkUrl }: GetAppSectionProps) => {
    const { t } = useTranslation()

    return (
        <Card>
            <a href={apkUrl}>
                <Button block variant="solid" type="button">
                    {t('download.button')}
                </Button>
            </a>
            <p className="mt-2 text-center">{t('download.androidOnly')}</p>
            <div className="mx-auto mt-4 w-fit rounded-xl bg-white p-3">
                <QRCodeSVG value={apkUrl} size={168} />
            </div>
            <p className="mt-2 text-center">{t('download.scan')}</p>
            <h5 className="mb-2 mt-6">{t('download.stepsTitle')}</h5>
            <ol className="list-decimal space-y-1 ps-5">
                {STEPS.map((key) => (
                    <li key={key}>{t(`download.steps.${key}`)}</li>
                ))}
            </ol>
        </Card>
    )
}

export default GetApp
