import { useTranslation } from 'react-i18next'
import Avatar from '@/kit/ui/Avatar'
import Card from '@/kit/ui/Card'
import Tag from '@/kit/ui/Tag'
import { showTimestamp } from '../../../format'
import Fact from '../Fact'
import type { ProfileCardProps } from '../../interfaces'

const ProfileCard = ({ member }: ProfileCardProps) => {
    const { t } = useTranslation()

    return (
        <Card>
            <div className="mb-6 flex flex-wrap items-center gap-4">
                <Avatar
                    size={64}
                    shape="circle"
                    src={member.avatarUrl ?? undefined}
                    alt=""
                >
                    {member.displayName.charAt(0)}
                </Avatar>
                <div>
                    <h4>{`${member.firstName} ${member.lastName}`.trim()}</h4>
                    <p>
                        {t(`gym.members.roles.${member.roleName}`, {
                            defaultValue: member.roleName,
                        })}
                    </p>
                </div>
                <Tag>{t(`gym.members.status.${member.status}`)}</Tag>
            </div>
            <dl className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                <Fact
                    label={t('gym.memberDetails.points')}
                    value={member.points}
                />
                <Fact
                    label={t('gym.memberDetails.lifetimePoints')}
                    value={member.lifetimePoints}
                />
                <Fact
                    label={t('gym.memberDetails.level')}
                    value={member.levelName}
                />
                <Fact
                    label={t('gym.members.lastVisit')}
                    value={
                        member.lastVisitAt
                            ? showTimestamp(member.lastVisitAt)
                            : t('gym.members.never')
                    }
                />
                <Fact
                    label={t('gym.memberDetails.joined')}
                    value={showTimestamp(member.joinedAt)}
                />
                <Fact
                    label={t('gym.memberDetails.memberNumber')}
                    value={member.memberNumber ?? '—'}
                />
            </dl>
        </Card>
    )
}

export default ProfileCard
