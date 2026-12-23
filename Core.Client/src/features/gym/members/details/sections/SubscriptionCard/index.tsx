import { useTranslation } from 'react-i18next'
import Card from '@/kit/ui/Card'
import Tag from '@/kit/ui/Tag'
import { showGymDate, showMoney } from '../../../format'
import Fact from '../Fact'
import type { SubscriptionCardProps } from '../../interfaces'

const SubscriptionCard = ({
    subscription,
    currency,
}: SubscriptionCardProps) => {
    const { t } = useTranslation()

    return (
        <Card>
            <div className="mb-4 flex items-center gap-3">
                <h5>{t('gym.members.subscription')}</h5>
                {subscription && (
                    <Tag>
                        {t(
                            `gym.members.subscriptionStatus.${subscription.status}`,
                        )}
                    </Tag>
                )}
            </div>
            {subscription ? (
                <dl className="grid gap-4 sm:grid-cols-2">
                    <Fact
                        label={t('gym.memberDetails.plan')}
                        value={subscription.planName}
                    />
                    <Fact
                        label={t('gym.memberDetails.period')}
                        value={`${showGymDate(subscription.startsOn)} – ${showGymDate(subscription.expiresOn)}`}
                    />
                    <Fact
                        label={t('gym.memberDetails.price')}
                        value={showMoney(
                            subscription.priceAtPurchase -
                                subscription.discountAmount,
                            currency,
                        )}
                    />
                    {subscription.frozenDays > 0 && (
                        <Fact
                            label={t('gym.memberDetails.frozenDays')}
                            value={subscription.frozenDays}
                        />
                    )}
                </dl>
            ) : (
                <p>{t('gym.memberDetails.noSubscription')}</p>
            )}
        </Card>
    )
}

export default SubscriptionCard
