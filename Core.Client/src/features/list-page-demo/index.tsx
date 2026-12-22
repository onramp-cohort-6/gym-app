import ListPage from '@/components/ListPage'
import useListPageDemo from './hooks'
import RoleDemoForm from './sections/RoleDemoForm'
import RoleLevelFilter from './sections/RoleLevelFilter'

/** Roles list built with the shared list-page pattern (`src/components/ListPage`). Reference for new list pages. */
const ListPageDemo = () => {
    const { state, columns, levelOptions } = useListPageDemo()

    return (
        <ListPage
            title="Roles (list-page pattern)"
            state={state}
            columns={columns}
            filtersSlot={
                <RoleLevelFilter
                    value={state.filters.level}
                    options={levelOptions}
                    onChange={(level) => state.setFilters({ level })}
                />
            }
            renderForm={(context) => <RoleDemoForm {...context} />}
        />
    )
}

export default ListPageDemo
