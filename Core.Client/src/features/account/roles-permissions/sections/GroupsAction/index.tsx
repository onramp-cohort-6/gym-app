import Button from '@/kit/ui/Button'
import { useRolePermissionsStore } from '../../store/rolePermissionsStore'

const GroupsAction = () => {
    const { setRoleDialog } = useRolePermissionsStore()

    return (
        <div>
            <Button
                variant="solid"
                onClick={() =>
                    setRoleDialog({
                        type: 'new',
                        open: true,
                    })
                }
            >
                Create role
            </Button>
        </div>
    )
}

export default GroupsAction
