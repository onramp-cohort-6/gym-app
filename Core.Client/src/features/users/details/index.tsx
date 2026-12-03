import Card from '@/kit/ui/Card'
import Tabs from '@/kit/ui/Tabs'
import Loading from '@/kit/shared/Loading'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import UserProfileSection from './sections/UserProfileSection'
import UserActivitySection from './sections/UserActivitySection'
import useUserDetails from './hooks'
import { useNavigate, useParams } from 'react-router'

const { TabNav, TabList, TabContent } = Tabs

const UserDetails = () => {
    const {
        user,
        role,
        isSuperAdmin,
        activityLog,
        loading,
        activityLoading,
        deleteDialogOpen,
        setDeleteDialogOpen,
        onDelete,
        onToggleActive,
    } = useUserDetails()
    const { id } = useParams<{ id: string }>()
    const navigate = useNavigate()

    return (
        <>
            <Loading loading={loading}>
                {user && (
                    <div className="flex flex-col xl:flex-row gap-4">
                        <div className="min-w-[330px] 2xl:min-w-[400px]">
                            <UserProfileSection
                                user={user}
                                role={role}
                                isSuperAdmin={isSuperAdmin}
                                onEditClick={() =>
                                    navigate(`/users/${id}/edit`)
                                }
                                onDeleteClick={() => setDeleteDialogOpen(true)}
                                onToggleActiveClick={onToggleActive}
                            />
                        </div>
                        <Card className="w-full">
                            <Tabs defaultValue="activity">
                                <TabList>
                                    <TabNav value="activity">Activity</TabNav>
                                </TabList>
                                <div className="p-4">
                                    <TabContent value="activity">
                                        <UserActivitySection
                                            activityLog={activityLog}
                                            loading={activityLoading}
                                        />
                                    </TabContent>
                                </div>
                            </Tabs>
                        </Card>
                    </div>
                )}
            </Loading>
            <ConfirmDialog
                isOpen={deleteDialogOpen}
                type="danger"
                title="Delete user"
                onClose={() => setDeleteDialogOpen(false)}
                onRequestClose={() => setDeleteDialogOpen(false)}
                onCancel={() => setDeleteDialogOpen(false)}
                onConfirm={onDelete}
            >
                <p>
                    Are you sure you want to delete this user? This action
                    cannot be undone.
                </p>
            </ConfirmDialog>
        </>
    )
}

export default UserDetails
