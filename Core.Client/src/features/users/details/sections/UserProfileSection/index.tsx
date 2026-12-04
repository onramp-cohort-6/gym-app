import Card from '@/kit/ui/Card'
import Button from '@/kit/ui/Button'
import Avatar from '@/kit/ui/Avatar'
import Tag from '@/kit/ui/Tag'
import Tooltip from '@/kit/ui/Tooltip'
import dayjs from 'dayjs'
import {
    PiPencilDuotone,
    PiTrashDuotone,
    PiProhibitDuotone,
    PiCheckCircleDuotone,
    PiUserDuotone,
} from 'react-icons/pi'
import {
    FaFacebookF,
    FaXTwitter,
    FaLinkedinIn,
    FaPinterestP,
} from 'react-icons/fa6'
import { genderLabel } from '@/domain/constants/gender.constant'
import type { UserProfileSectionProps } from '../../interfaces'

type InfoFieldProps = { title: string; value?: string | null }

const InfoField = ({ title, value }: InfoFieldProps) => (
    <div>
        <span className="font-semibold">{title}</span>
        <p className="heading-text font-bold mt-0.5">{value ?? '—'}</p>
    </div>
)

const UserProfileSection = ({
    user,
    role,
    isSuperAdmin,
    onEditClick,
    onDeleteClick,
    onToggleActiveClick,
}: UserProfileSectionProps) => {
    const handleSocialNavigate = (link: string) => {
        // 'noopener,noreferrer' are real window features; the old 'rel=...' string was ignored,
        // leaving window.opener reachable from the opened page (reverse tabnabbing).
        const target = link.replace(/^[a-z][a-z0-9+.-]*:\/\//i, '')
        window.open(`https://${target}`, '_blank', 'noopener,noreferrer')
    }

    return (
        <Card className="w-full">
            <div className="flex justify-end">
                {isSuperAdmin && (
                    <Tooltip title="Edit user">
                        <button
                            className="close-button button-press-feedback"
                            type="button"
                            onClick={onEditClick}
                        >
                            <PiPencilDuotone />
                        </button>
                    </Tooltip>
                )}
            </div>
            <div className="flex flex-col xl:justify-between h-full 2xl:min-w-[360px] mx-auto">
                <div className="flex xl:flex-col items-center gap-4 mt-6">
                    <Avatar
                        size={90}
                        shape="circle"
                        src={user.avatarUrl ?? undefined}
                        icon={<PiUserDuotone />}
                    />
                    <div className="xl:text-center">
                        <h4 className="font-bold">{user.displayName ?? '—'}</h4>
                        <p className="text-sm text-gray-500 mt-1">
                            {user.email}
                        </p>
                    </div>
                </div>
                <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-1 gap-y-7 gap-x-4 mt-10">
                    <div>
                        <span className="font-semibold">Status</span>
                        <div className="mt-1">
                            <Tag
                                className={
                                    user.isActive
                                        ? 'bg-emerald-100 text-emerald-700'
                                        : 'bg-gray-100 text-gray-500'
                                }
                            >
                                {user.isActive ? 'Active' : 'Inactive'}
                            </Tag>
                        </div>
                    </div>
                    <InfoField title="Username" value={user.username} />
                    <InfoField title="Phone" value={user.phoneNumber} />
                    <InfoField title="Date of Birth" value={user.dateOfBirth} />
                    <InfoField
                        title="Gender"
                        value={genderLabel(user.gender)}
                    />
                    <InfoField
                        title="Last Online"
                        value={
                            user.lastOnline
                                ? dayjs
                                      .unix(user.lastOnline)
                                      .format('DD MMM YYYY hh:mm A')
                                : null
                        }
                    />
                    <InfoField title="Role" value={role?.name ?? user.roleId} />
                    <InfoField
                        title="Role Level"
                        value={
                            user.roleLevel != null
                                ? String(user.roleLevel)
                                : undefined
                        }
                    />
                    <InfoField
                        title="Workspace"
                        value={user.workspaceId ?? 'None'}
                    />
                    <div className="mb-2">
                        <span className="font-semibold">Social</span>
                        <div className="flex mt-4 gap-2">
                            <Button
                                size="sm"
                                icon={
                                    <FaFacebookF className="text-[#2259f2]" />
                                }
                                disabled={!user.facebook}
                                onClick={() =>
                                    user.facebook &&
                                    handleSocialNavigate(user.facebook)
                                }
                            />
                            <Button
                                size="sm"
                                icon={
                                    <FaXTwitter className="text-black dark:text-white" />
                                }
                                disabled={!user.twitter}
                                onClick={() =>
                                    user.twitter &&
                                    handleSocialNavigate(user.twitter)
                                }
                            />
                            <Button
                                size="sm"
                                icon={
                                    <FaLinkedinIn className="text-[#155fb8]" />
                                }
                                disabled={!user.linkedIn}
                                onClick={() =>
                                    user.linkedIn &&
                                    handleSocialNavigate(user.linkedIn)
                                }
                            />
                            <Button
                                size="sm"
                                icon={
                                    <FaPinterestP className="text-[#df0018]" />
                                }
                                disabled={!user.pinterest}
                                onClick={() =>
                                    user.pinterest &&
                                    handleSocialNavigate(user.pinterest)
                                }
                            />
                        </div>
                    </div>
                </div>
                <div className="flex flex-col gap-4 mt-10">
                    {isSuperAdmin && (
                        <Button
                            block
                            variant="default"
                            icon={
                                user.isActive ? (
                                    <PiProhibitDuotone />
                                ) : (
                                    <PiCheckCircleDuotone />
                                )
                            }
                            customColorClass={() =>
                                user.isActive
                                    ? 'text-amber-600 hover:border-amber-500 hover:ring-1 ring-amber-500 hover:text-amber-600'
                                    : 'text-emerald-600 hover:border-emerald-500 hover:ring-1 ring-emerald-500 hover:text-emerald-600'
                            }
                            onClick={onToggleActiveClick}
                        >
                            {user.isActive
                                ? 'Deactivate User'
                                : 'Activate User'}
                        </Button>
                    )}
                    {isSuperAdmin && (
                        <Button
                            block
                            customColorClass={() =>
                                'text-error hover:border-error hover:ring-1 ring-error hover:text-error'
                            }
                            icon={<PiTrashDuotone />}
                            onClick={onDeleteClick}
                        >
                            Delete User
                        </Button>
                    )}
                </div>
            </div>
        </Card>
    )
}

export default UserProfileSection
