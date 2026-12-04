import Checkbox from '@/kit/ui/Checkbox'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import { PiMagnifyingGlassDuotone } from 'react-icons/pi'
import type { LogActionProps } from '../../interfaces'

const TYPES = [
    { key: 'UPDATE-TICKET', label: 'Update' },
    { key: 'COMMENT', label: 'Comment' },
    { key: 'COMMENT-MENTION', label: 'Mention' },
    { key: 'ASSIGN-TICKET', label: 'Assign' },
    { key: 'ADD-TAGS-TO-TICKET', label: 'Tags' },
    { key: 'ADD-FILES-TO-TICKET', label: 'Files' },
    { key: 'CREATE-TICKET', label: 'Create' },
]

const LogAction = ({
    isAdmin,
    selectedTypes,
    showMentionedOnly,
    userFilter,
    onFilterChange,
    onCheckboxChange,
    onUserFilterChange,
}: LogActionProps) => {
    return (
        <div className="flex flex-col gap-3 mb-4">
            {isAdmin && (
                <div className="flex items-center gap-2">
                    <PiMagnifyingGlassDuotone className="text-gray-400" />
                    <Input
                        placeholder="Filter by user name..."
                        value={userFilter}
                        className="max-w-xs"
                        onChange={(e) => onUserFilterChange(e.target.value)}
                    />
                    <span className="text-xs text-gray-400">
                        Admin — viewing all users
                    </span>
                </div>
            )}
            <div className="flex flex-wrap items-center gap-2">
                {TYPES.map((t) => (
                    <Button
                        key={t.key}
                        size="sm"
                        variant={
                            selectedTypes.includes(t.key) ? 'solid' : 'default'
                        }
                        onClick={() => onFilterChange(t.key)}
                    >
                        {t.label}
                    </Button>
                ))}
                <Checkbox
                    checked={showMentionedOnly}
                    onChange={(val) => onCheckboxChange(val)}
                >
                    Show mentioned only
                </Checkbox>
            </div>
        </div>
    )
}

export default LogAction
