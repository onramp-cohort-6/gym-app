import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import useServices from './hooks'
import ServiceForm from './sections/ServiceForm'
import ServiceKindFilter from './sections/ServiceKindFilter'

const Services = () => {
    const { t } = useTranslation()
    const { state, columns, detail, kindOptions } = useServices()

    return (
        <ListPage
            title={t('gymServices.title')}
            state={state}
            columns={columns}
            searchable={false}
            filtersSlot={
                <ServiceKindFilter
                    value={state.filters.kind}
                    options={kindOptions}
                    onChange={(kind) => state.setFilters({ kind })}
                />
            }
            renderForm={(context) => (
                <ServiceForm {...context} detail={detail} />
            )}
        />
    )
}

export default Services
