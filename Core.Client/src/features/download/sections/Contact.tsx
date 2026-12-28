import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import type { ContactSectionProps } from '../interfaces'

const Contact = ({ whatsAppHref, email }: ContactSectionProps) => {
    const { t } = useTranslation()

    if (!whatsAppHref && !email) return null

    return (
        <Card>
            <h4 className="mb-4 text-center">{t('download.ownerTitle')}</h4>
            <div className="flex flex-col gap-2">
                {whatsAppHref && (
                    <a href={whatsAppHref} target="_blank" rel="noreferrer">
                        <Button block variant="solid" type="button">
                            {t('download.whatsApp')}
                        </Button>
                    </a>
                )}
                {email && (
                    <a href={`mailto:${email}`}>
                        <Button block type="button">
                            <span dir="ltr">{email}</span>
                        </Button>
                    </a>
                )}
            </div>
        </Card>
    )
}

export default Contact
