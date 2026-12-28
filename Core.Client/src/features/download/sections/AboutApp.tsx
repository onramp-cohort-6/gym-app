import { useTranslation } from 'react-i18next'
import Card from '@/kit/ui/Card'

const HIGHLIGHTS = ['booking', 'challenges', 'checkIn', 'community'] as const

const AboutApp = () => {
    const { t } = useTranslation()

    return (
        <Card>
            <p>{t('download.about')}</p>
            <ul className="mt-4 grid grid-cols-2 gap-2">
                {HIGHLIGHTS.map((key) => (
                    <li
                        key={key}
                        className="rounded-lg bg-gray-100 p-3 text-center font-semibold heading-text dark:bg-gray-700"
                    >
                        {t(`download.highlights.${key}`)}
                    </li>
                ))}
            </ul>
        </Card>
    )
}

export default AboutApp
