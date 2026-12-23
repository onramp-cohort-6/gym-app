import { useTranslation } from 'react-i18next'
import Card from '@/kit/ui/Card'
import Tag from '@/kit/ui/Tag'
import { showGymDate, showMoney } from '../../../format'
import type { DuesCardProps } from '../../interfaces'

const DuesCard = ({ dues, currency }: DuesCardProps) => {
    const { t } = useTranslation()

    return (
        <Card>
            <h5 className="mb-4">{t('gym.memberDetails.duesTitle')}</h5>
            {dues.length === 0 ? (
                <p>{t('gym.memberDetails.noDues')}</p>
            ) : (
                <ul className="flex flex-col gap-3">
                    {dues.map((due) => (
                        <li
                            key={due.id}
                            className="flex flex-wrap items-center gap-3"
                        >
                            <span className="font-semibold heading-text">
                                {showMoney(due.amount, currency)}
                            </span>
                            <span>
                                {t('gym.memberDetails.dueOn', {
                                    date: showGymDate(due.dueOn),
                                })}
                            </span>
                            {due.status === 'Overdue' && (
                                <Tag>{t('gym.memberDetails.overdue')}</Tag>
                            )}
                        </li>
                    ))}
                </ul>
            )}
        </Card>
    )
}

export default DuesCard
