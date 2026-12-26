import { useTranslation } from 'react-i18next'
import Tabs from '@/kit/ui/Tabs'
import Unavailable from '@/features/gym/shared/Unavailable'
import useComeback from './hooks'
import Candidates from './sections/Candidates'
import Rules from './sections/Rules'
import type { ComebackTab } from './interfaces'

const { TabList, TabNav, TabContent } = Tabs

/** M10 Comeback: the members who stopped coming, and the rules that find them. */
const Comeback = () => {
    const { t } = useTranslation()
    const { tab, setTab, candidates, rules, unavailable } = useComeback()

    if (unavailable) return <Unavailable title={t('comeback.title')} />

    return (
        <Tabs value={tab} onChange={(value) => setTab(value as ComebackTab)}>
            <TabList className="mb-4">
                <TabNav value="candidates">{t('comeback.cases.title')}</TabNav>
                <TabNav value="rules">{t('comeback.rules.title')}</TabNav>
            </TabList>
            <TabContent value="candidates">
                <Candidates candidates={candidates} />
            </TabContent>
            <TabContent value="rules">
                <Rules rules={rules} />
            </TabContent>
        </Tabs>
    )
}

export default Comeback
