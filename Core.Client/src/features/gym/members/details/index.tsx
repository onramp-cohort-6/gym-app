import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Spinner from '@/kit/ui/Spinner'
import Container from '@/kit/shared/Container'
import useMemberDetails from './hooks'
import useLeaveChoice from './hooks/useLeaveChoice'
import DuesCard from './sections/DuesCard'
import LeaveChoiceCard from './sections/LeaveChoiceCard'
import ProfileCard from './sections/ProfileCard'
import SubscriptionCard from './sections/SubscriptionCard'

const MESSAGE = {
    notFound: 'gym.memberDetails.notFound',
    unavailable: 'gym.members.unavailable',
    error: 'gym.memberDetails.loadFailed',
} as const

/**
 * One member as staff see them: points, last visit, subscription and open dues (M1.9). For a member who
 * left, the gym's side of the leave choice (M1.7).
 */
const MemberDetails = () => {
    const { t } = useTranslation()
    const { status, member, currency, showSubscription, showDues, reload } =
        useMemberDetails()
    const leaveChoice = useLeaveChoice(member, reload)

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
                    {leaveChoice.canChoose && (
                        <LeaveChoiceCard
                            memberName={member.displayName}
                            choice={leaveChoice}
                        />
                    )}
                    {(showSubscription || showDues) && (
                        <div className="grid items-start gap-4 lg:grid-cols-2">
                            {showSubscription && (
                                <SubscriptionCard
                                    subscription={member.currentSubscription}
                                    currency={currency}
                                />
                            )}
                            {showDues && (
                                <DuesCard
                                    dues={member.openDues}
                                    currency={currency}
                                />
                            )}
                        </div>
                    )}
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
