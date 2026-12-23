import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import RuleForm from './RuleForm'
import type { RulesProps } from '../interfaces'

const Rules = ({ rules }: RulesProps) => {
    const { t } = useTranslation()

    return (
        <ListPage
            title={t('comeback.rules.title')}
            state={rules.state}
            columns={rules.columns}
            searchable={false}
            pageSizes={[100]}
            renderForm={(context) => <RuleForm {...context} />}
        />
    )
}

export default Rules
