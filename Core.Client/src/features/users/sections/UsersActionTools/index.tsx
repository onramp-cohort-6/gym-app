import { useNavigate } from 'react-router'
import Button from '@/kit/ui/Button'
import {
    PiPlusDuotone,
    PiCloudArrowDownDuotone,
    PiUsersThreeDuotone,
} from 'react-icons/pi'
import type { UsersActionToolsProps } from '../../interfaces'

const UsersActionTools = ({ isSuperAdmin }: UsersActionToolsProps) => {
    const navigate = useNavigate()

    return (
        <div className="flex items-center gap-2">
            <Button variant="default" icon={<PiCloudArrowDownDuotone />}>
                Download
            </Button>
            {isSuperAdmin ? (
                <Button
                    variant="solid"
                    icon={<PiPlusDuotone />}
                    onClick={() => navigate('/users/new')}
                >
                    Add User
                </Button>
            ) : (
                // Identity writes are platform-admin only — everyone else
                // manages people through their own workspace's member list.
                <Button
                    variant="solid"
                    icon={<PiUsersThreeDuotone />}
                    onClick={() =>
                        navigate('/account/settings?view=workspaces')
                    }
                >
                    Manage members
                </Button>
            )}
        </div>
    )
}

export default UsersActionTools
