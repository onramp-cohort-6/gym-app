import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Spinner from '@/kit/ui/Spinner'
import Container from '@/kit/shared/Container'
import useMemberDetails from './hooks'
import DuesCard from './sections/DuesCard'
import ProfileCard from './sections/ProfileCard'
import SubscriptionCard from './sections/SubscriptionCard'

const MESSAGE = {
    notFound: 'gym.memberDetails.notFound',
    unavailable: 'gym.members.unavailable',
    error: 'gym.memberDetails.loadFailed',
} as const

/** One member as staff see them: points, last visit, subscription and open dues (M1.9). */
const MemberDetails = () => {
    const { t } = useTranslation()
    const { status, member, currency, reload } = useMemberDetails()

    return (
        <Container>
            <Link
                to="/gym/members"
                className="mb-4 inline-block font-semibold hover:text-primary"
            >
                {t('gym.memberDetails.back')}
            </Link>
            {status === 'loading' && <Spinner size={32} />}
            {status === 'ready' && member && (
                <div className="flex flex-col gap-4">
                    <ProfileCard member={member} />
                    <div className="grid items-start gap-4 lg:grid-cols-2">
                        <SubscriptionCard
                            subscription={member.currentSubscription}
                            currency={currency}
                        />
                        <DuesCard dues={member.openDues} currency={currency} />
                    </div>
                </div>
            )}
            {status !== 'loading' && status !== 'ready' && (
                <Card>
                    <p>{t(MESSAGE[status])}</p>
                    {status === 'error' && (
                        <Button className="mt-4" size="sm" onClick={reload}>
                            {t('gym.members.retry')}
                        </Button>
                    )}
                </Card>
            )}
        </Container>
    )
}

export default MemberDetails
