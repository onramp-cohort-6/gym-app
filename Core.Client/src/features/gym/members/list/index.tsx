import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import useMembers from '../hooks'
import MemberFilters from '../sections/MemberFilters'

/** The gym's members (M1.9): search, filter, open one. */
const MembersList = () => {
    const { t } = useTranslation()
    const { state, columns, statusOptions, roleOptions } = useMembers()

    return (
        <ListPage
            title={t('gym.members.title')}
            state={state}
            columns={columns}
            filtersSlot={
                <MemberFilters
                    filters={state.filters}
                    statusOptions={statusOptions}
                    roleOptions={roleOptions}
                    onChange={state.setFilters}
                />
            }
            renderForm={() => null}
        />
    )
}

export default MembersList
