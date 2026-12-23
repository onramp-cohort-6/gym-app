import { useTranslation } from 'react-i18next'
import Tag from '@/kit/ui/Tag'
import type { CaseStatusTagProps } from '../interfaces'

const CaseStatusTag = ({ status }: CaseStatusTagProps) => {
    const { t } = useTranslation()
    return <Tag>{t(`reportCases.statuses.${status}`)}</Tag>
}

export default CaseStatusTag
