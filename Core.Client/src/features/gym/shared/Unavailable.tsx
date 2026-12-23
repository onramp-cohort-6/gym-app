import { useTranslation } from 'react-i18next'
import Container from '@/kit/shared/Container'
import type { UnavailableProps } from './interfaces'

const Unavailable = ({ title }: UnavailableProps) => {
    const { t } = useTranslation()

    return (
        <Container>
            <h3 className="mb-4">{title}</h3>
            <p>{t('gym.unavailable')}</p>
        </Container>
    )
}

export default Unavailable
