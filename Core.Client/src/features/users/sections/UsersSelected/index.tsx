import Button from '@/kit/ui/Button'
import StickyFooter from '@/kit/shared/StickyFooter'
import type { UsersSelectedProps } from '../../interfaces'

const UsersSelected = ({
    selectedUsers,
    onDelete,
    onClear,
}: UsersSelectedProps) => {
    if (selectedUsers.length === 0) return null

    return (
        <StickyFooter
            className="flex items-center justify-between py-4 px-4 bg-white dark:bg-gray-800"
            stickyClass="border-t border-gray-200 dark:border-gray-700"
            defaultClass="rounded-xl border border-gray-200 dark:border-gray-700 mt-4"
        >
            <span className="text-sm font-medium">
                {selectedUsers.length} user(s) selected
            </span>
            <div className="flex items-center gap-3">
                <Button
                    size="sm"
                    customColorClass={() =>
                        'text-red-500 border-red-500 hover:bg-red-50'
                    }
                    onClick={onDelete}
                >
                    Delete
                </Button>
                <Button size="sm" variant="plain" onClick={onClear}>
                    Clear
                </Button>
            </div>
        </StickyFooter>
    )
}

export default UsersSelected
