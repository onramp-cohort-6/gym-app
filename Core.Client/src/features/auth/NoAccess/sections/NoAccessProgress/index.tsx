import { useTranslation } from 'react-i18next'
import Spinner from '@/kit/ui/Spinner'
import type { NoAccessProgressProps } from '../../interfaces'

const NoAccessProgress = ({ gymName }: NoAccessProgressProps) => {
    const { t } = useTranslation()

    return (
        <div className="flex flex-col items-center gap-4 text-center">
            <Spinner size={40} />
            <p className="font-semibold heading-text" role="status">
                {gymName
                    ? t('noAccess.opening', { gym: gymName })
                    : t('noAccess.checking')}
            </p>
        </div>
    )
}

export default NoAccessProgress
