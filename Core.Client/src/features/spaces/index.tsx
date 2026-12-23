import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import useSpaces from './hooks'
import SpaceForm from './sections/SpaceForm'

const Spaces = () => {
    const { t } = useTranslation()
    const { state, columns } = useSpaces()

    return (
        <ListPage
            title={t('gymSpaces.title')}
            state={state}
            columns={columns}
            searchable={false}
            renderForm={(context) => <SpaceForm {...context} />}
        />
    )
}

export default Spaces
