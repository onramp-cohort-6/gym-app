import { useTranslation } from 'react-i18next'
import ListPage from '@/components/ListPage'
import useReportCases from './hooks'
import ReportCaseDetail from './sections/ReportCaseDetail'
import ReportCaseFilters from './sections/ReportCaseFilters'

/** M9 report cases for staff: the list, and a drawer with one case and the actions on it. */
const ReportCases = () => {
    const { t } = useTranslation()
    const { state, columns, rowActions, detail, statusOptions, typeOptions } =
        useReportCases()

    return (
        <ListPage
            title={t('reportCases.title')}
            state={state}
            columns={columns}
            rowActions={rowActions}
            searchable={false}
            drawerWidth={560}
            filtersSlot={
                <ReportCaseFilters
                    filters={state.filters}
                    statusOptions={statusOptions}
                    typeOptions={typeOptions}
                    onChange={state.setFilters}
                />
            }
            renderForm={() => <ReportCaseDetail detail={detail} />}
        />
    )
}

export default ReportCases
