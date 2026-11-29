import useRolesState from './hooks'
import RolesTableSection from './sections/RolesTableSection'
import RoleFormModal from './sections/RoleFormModal'
import AssignPermissionsModal from './sections/AssignPermissionsModal'
import DeleteRoleModal from './sections/DeleteRoleModal'
import DebounceInput from '@/kit/shared/DebouceInput'
import Button from '@/kit/ui/Button'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import { PiPlusDuotone } from 'react-icons/pi'

const Roles = () => {
    const state = useRolesState()

    return (
        <Container>
            <div className="flex items-center justify-between mb-4">
                <h3>Roles</h3>
                <Button
                    variant="solid"
                    icon={<PiPlusDuotone />}
                    onClick={state.openCreate}
                >
                    Add Role
                </Button>
            </div>
            <AdaptiveCard>
                <div className="mb-4">
                    <DebounceInput
                        placeholder="Search roles..."
                        onChange={(e) => state.handleSearch(e.target.value)}
                    />
                </div>
                <RolesTableSection
                    roles={state.roles}
                    total={state.total}
                    tableData={state.tableData}
                    loading={state.loading}
                    onEdit={state.openEdit}
                    onAssign={state.openAssign}
                    onDelete={state.openDelete}
                    onSort={state.handleSort}
                    onPageChange={state.handlePageChange}
                />
            </AdaptiveCard>

            <RoleFormModal
                open={state.isFormOpen}
                role={state.selectedRole}
                allPermissions={state.allPermissions}
                onClose={state.closeModals}
                onSubmit={state.submitForm}
            />
            <AssignPermissionsModal
                open={state.isAssignOpen}
                role={state.selectedRole}
                allPermissions={state.allPermissions}
                currentPermissionNames={state.currentPermissionNames}
                onClose={state.closeModals}
                onSubmit={state.submitAssign}
            />
            <DeleteRoleModal
                open={state.isDeleteOpen}
                role={state.selectedRole}
                onClose={state.closeModals}
                onConfirm={state.confirmDelete}
            />
        </Container>
    )
}

export default Roles
