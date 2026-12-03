import useWorkspacesState from './hooks'
import WorkspacesTableSection from './sections/WorkspacesTableSection'
import WorkspacesTableTools from './sections/WorkspacesTableTools'
import WorkspaceFormModal from './sections/WorkspaceFormModal'
import WorkspaceMembersDrawer from './sections/WorkspaceMembersDrawer'
import WorkspaceSuspensionDialog from './sections/WorkspaceSuspensionDialog'
import AddMemberDialog from '@/features/workspace-switcher/AddMemberDialog'
import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Button from '@/kit/ui/Button'
import WorkspaceFeaturesDrawer from '@/components/FeatureSwitches/WorkspaceFeaturesDrawer'
import { PiPlusDuotone } from 'react-icons/pi'

/**
 * Super Admin's "see and manage every workspace" console — the everyday,
 * per-workspace-membership view lives in the header's WorkspaceSwitcher instead; this page is
 * the system-wide one, gated to super_admin in routes.config.
 */
const Workspaces = () => {
    const state = useWorkspacesState()

    return (
        <Container>
            <div className="flex items-center justify-between mb-4">
                <h3>Workspaces</h3>
                <Button
                    variant="solid"
                    icon={<PiPlusDuotone />}
                    onClick={state.openCreate}
                >
                    Add Workspace
                </Button>
            </div>
            <AdaptiveCard>
                <div className="mb-4">
                    <WorkspacesTableTools onSearch={state.handleSearch} />
                </div>
                <WorkspacesTableSection
                    workspaces={state.workspaces}
                    total={state.total}
                    tableData={state.tableData}
                    loading={state.loading}
                    onAdd={state.openCreate}
                    onManageMembers={state.openManageMembers}
                    onViewMembers={state.openViewMembers}
                    onManageFeatures={state.openFeatures}
                    onSuspend={state.openSuspend}
                    onReactivate={state.openReactivate}
                    onSort={state.handleSort}
                    onPageChange={state.handlePageChange}
                />
            </AdaptiveCard>

            <WorkspaceFormModal
                open={state.isFormOpen}
                onClose={state.closeModals}
                onSubmit={state.submitForm}
            />

            <AddMemberDialog
                open={state.managingMemberFor !== null}
                workspaceId={state.managingMemberFor?.id ?? ''}
                workspaceName={state.managingMemberFor?.name ?? ''}
                onClose={state.closeManageMembers}
                onAdded={state.reload}
            />

            <WorkspaceFeaturesDrawer
                workspaceId={state.featuresFor?.id ?? null}
                workspaceName={state.featuresFor?.name ?? ''}
                onClose={state.closeFeatures}
            />

            <WorkspaceSuspensionDialog
                workspace={state.suspensionFor?.workspace ?? null}
                mode={state.suspensionFor?.mode ?? 'suspend'}
                busy={state.suspensionBusy}
                onClose={state.closeSuspension}
                onConfirm={state.confirmSuspension}
            />

            <WorkspaceMembersDrawer
                open={state.viewingMembersFor !== null}
                workspaceId={state.viewingMembersFor?.id ?? null}
                workspaceName={state.viewingMembersFor?.name ?? null}
                onClose={state.closeViewMembers}
            />
        </Container>
    )
}

export default Workspaces
