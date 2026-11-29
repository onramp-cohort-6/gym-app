import Spinner from '@/kit/ui/Spinner'
import type { MyPermissionsSectionProps } from '../../interfaces'

const MyPermissionsSection = ({
    myPermissions,
    loading,
}: MyPermissionsSectionProps) => {
    if (loading) {
        return (
            <div className="flex justify-center items-center py-16">
                <Spinner size={32} />
            </div>
        )
    }

    return (
        <div>
            <h4 className="text-base font-semibold mb-3">
                My Permissions
                <span className="ml-2 text-sm font-normal text-gray-400">
                    ({myPermissions.length})
                </span>
            </h4>
            {myPermissions.length === 0 ? (
                <p className="text-gray-400 text-sm py-4">
                    No permissions assigned.
                </p>
            ) : (
                <div className="flex flex-wrap gap-2">
                    {myPermissions.map((name: string) => (
                        <span
                            key={name}
                            className="inline-flex items-center px-3 py-1 rounded-full text-xs font-medium bg-primary/10 text-primary border border-primary/20"
                        >
                            {name}
                        </span>
                    ))}
                </div>
            )}
        </div>
    )
}

export default MyPermissionsSection
