import { useTranslation } from 'react-i18next'
import Tabs from '@/kit/ui/Tabs'
import useMembersTabs from './hooks/useMembersTabs'
import JoinRequests from './join-requests'
import MembersList from './list'
import type { MembersTab } from './interfaces'

const { TabNav, TabList } = Tabs

/** The gym's members (M1.9) and the people waiting to join (M1.17), each for the staff who may see it. */
const Members = () => {
    const { t } = useTranslation()
    const { tabs, active, select } = useMembersTabs()

    return (
        <>
            {tabs.length > 1 && (
                <Tabs
                    className="mb-4"
                    value={active}
                    onChange={(value) => select(value as MembersTab)}
                >
                    <TabList>
                        {tabs.map((tab) => (
                            <TabNav key={tab} value={tab}>
                                {t(`gym.members.tabs.${tab}`)}
                            </TabNav>
                        ))}
                    </TabList>
                </Tabs>
            )}
            {active === 'members' && <MembersList />}
            {active === 'pending' && <JoinRequests />}
        </>
    )
}

export default Members
