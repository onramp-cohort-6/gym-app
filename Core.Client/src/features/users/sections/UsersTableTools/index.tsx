import DebounceInput from '@/kit/shared/DebouceInput'
import Button from '@/kit/ui/Button'
import { PiFunnelDuotone } from 'react-icons/pi'
import type { UsersTableToolsProps } from '../../interfaces'

const UsersTableTools = ({ onSearch, onFilterOpen }: UsersTableToolsProps) => {
    return (
        <div className="flex items-center gap-2">
            <DebounceInput
                placeholder="Search users..."
                onChange={(e) => onSearch(e.target.value)}
            />
            <Button
                variant="default"
                icon={<PiFunnelDuotone />}
                onClick={onFilterOpen}
            >
                Filter
            </Button>
        </div>
    )
}

export default UsersTableTools
