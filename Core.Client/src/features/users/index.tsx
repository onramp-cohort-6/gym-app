import useUsersState from './hooks'
import { useNavigate } from 'react-router'
import UsersTableSection from './sections/UsersTableSection'
import UsersActionTools from './sections/UsersActionTools'
import UsersTableTools from './sections/UsersTableTools'
import UsersFilter from './sections/UsersFilter'
import UsersSelected from './sections/UsersSelected'
import DeleteUserModal from './sections/DeleteUserModal'
import ResetPasswordModal from './sections/ResetPasswordModal'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'

const Users = () => {
    const state = useUsersState()
    const navigate = useNavigate()

    return (
        <Container>
            <div className="flex items-center justify-between mb-4">
                <h3>Users</h3>
                <UsersActionTools isSuperAdmin={state.isSuperAdmin} />
            </div>
            <AdaptiveCard>
                <div className="mb-4">
                    <UsersTableTools
                        tableData={state.tableData}
                        onSearch={state.handleSearch}
                        onFilterOpen={state.handleToggleFilter}
                    />
                </div>
                <UsersTableSection
                    users={state.users}
                    roles={state.roles}
                    workspaces={state.workspaces}
                    total={state.total}
                    tableData={state.tableData}
                    selectedUsers={state.selectedUsers}
                    loading={state.loading}
                    isSuperAdmin={state.isSuperAdmin}
                    currentUserId={state.currentUserId}
                    pendingUserIds={state.pendingUserIds}
                    onView={(u) =>
                        navigate(
                            u.id === state.currentUserId
                                ? '/account/settings'
                                : `/users/${u.id}`,
                        )
                    }
                    onEdit={(u) => navigate(`/users/${u.id}/edit`)}
                    onDelete={state.openDelete}
                    onRestore={state.handleRestore}
                    onResetPassword={state.openResetPassword}
                    onToggleActive={state.handleToggleActive}
                    onSort={state.handleSort}
                    onPageChange={state.handlePageChange}
                    onSelectOne={state.handleSelectOne}
                />
            </AdaptiveCard>
            <UsersFilter
                open={state.filterOpen}
                filterData={state.filterData}
                roles={state.roles}
                workspaces={state.workspaces}
                onClose={state.handleToggleFilter}
                onApply={state.handleFilter}
            />
            {state.isSuperAdmin && (
                <UsersSelected
                    selectedUsers={state.selectedUsers}
                    onDelete={state.handleDeleteSelected}
                    onClear={state.handleClearSelection}
                />
            )}

            <DeleteUserModal
                open={state.isDeleteOpen}
                user={state.selectedUser}
                isSuperAdmin={state.isSuperAdmin}
                onClose={state.closeModals}
                onConfirm={state.confirmDelete}
            />
            <ResetPasswordModal
                open={state.isResetPasswordOpen}
                user={state.selectedUser}
                onClose={state.closeModals}
                onConfirm={state.confirmResetPassword}
            />
        </Container>
    )
}

export default Users
