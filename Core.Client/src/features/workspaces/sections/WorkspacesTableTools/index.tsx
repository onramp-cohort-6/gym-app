import DebounceInput from '@/kit/shared/DebouceInput'
import type { WorkspacesTableToolsProps } from '../../interfaces'

const WorkspacesTableTools = ({ onSearch }: WorkspacesTableToolsProps) => {
    return (
        <div className="flex items-center gap-2">
            <DebounceInput
                placeholder="Search workspaces..."
                onChange={(e) => onSearch(e.target.value)}
            />
        </div>
    )
}

export default WorkspacesTableTools
