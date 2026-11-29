import Container from '@/kit/shared/Container'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import RolesGroups from './sections/RolesGroups'
import GroupsAction from './sections/GroupsAction'
import UserAction from './sections/UserAction'
import UserTable from './sections/UserTable'
import UserSelected from './sections/UserSelected'
import AccessDialog from './sections/AccessDialog'
import useRolePermissionsRoles from './hooks/useRolePermissionsRoles'
import useRolePermissionsUsers from './hooks/useRolePermissionsUsers'

const RolesPermissions = () => {
    const {
        userList,
        userListTotal,
        isLoading: userLoading,
        mutate: userMutate,
    } = useRolePermissionsUsers()
    const { roleList, mutate: roleMutate } = useRolePermissionsRoles()

    return (
        <>
            <Container>
                <div className="mb-6">
                    <div className="flex items-center justify-between mb-6">
                        <h3>Roles & Permissions</h3>
                        <GroupsAction />
                    </div>
                    <div className="mb-10">
                        <RolesGroups roleList={roleList} />
                    </div>
                </div>
                <div>
                    <div className="flex items-center justify-between mb-4">
                        <h3>All accounts</h3>
                    </div>
                    <AdaptiveCard>
                        <div className="mb-4">
                            <UserAction />
                        </div>
                        <UserTable
                            userList={userList}
                            userListTotal={userListTotal}
                            isLoading={userLoading}
                            mutate={userMutate}
                            roleList={roleList}
                        />
                    </AdaptiveCard>
                </div>
            </Container>
            <AccessDialog roleList={roleList} mutate={roleMutate} />
            <UserSelected
                userList={userList}
                userListTotal={userListTotal}
                mutate={userMutate}
            />
        </>
    )
}

export default RolesPermissions
