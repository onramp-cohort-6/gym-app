import Avatar from '@/kit/ui/Avatar'
import Dropdown from '@/kit/ui/Dropdown'
import Drawer from '@/kit/ui/Drawer'
import withHeaderItem from '@/utils/hoc/withHeaderItem'
import { useSessionUser } from '@/store/authStore'
import { useThemeStore } from '@/store/themeStore'
import { Link } from 'react-router'
import {
    PiUserDuotone,
    PiSignOutDuotone,
    PiSlidersHorizontalDuotone,
    PiClockCounterClockwiseDuotone,
    PiFileTextDuotone,
    PiPaletteDuotone,
} from 'react-icons/pi'
import { useAuth } from '@/auth'
import SidePanelContent from './SidePanel/SidePanelContent'

const _UserDropdown = () => {
    const { avatar, userName, email } = useSessionUser((state) => state.user)
    const { signOut } = useAuth()

    const panelExpand = useThemeStore((state) => state.panelExpand)
    const direction = useThemeStore((state) => state.direction)
    const setPanelExpand = useThemeStore((state) => state.setPanelExpand)

    const openPreferences = () => {
        setPanelExpand(true)
    }

    const closePreferences = () => {
        setPanelExpand(false)

        if (document) {
            const bodyClassList = document.body.classList
            if (bodyClassList.contains('drawer-lock-scroll')) {
                bodyClassList.remove('drawer-lock-scroll', 'drawer-open')
            }
        }
    }

    const avatarProps = {
        ...(avatar ? { src: avatar } : { icon: <PiUserDuotone /> }),
    }

    return (
        <>
            <Dropdown
                className="flex"
                toggleClassName="flex items-center"
                renderTitle={
                    <div className="cursor-pointer flex items-center">
                        <Avatar size={32} {...avatarProps} />
                    </div>
                }
                placement="bottom-end"
            >
                <Dropdown.Item variant="header">
                    <div className="py-2 px-3 flex items-center gap-3">
                        <Avatar {...avatarProps} />
                        <div>
                            <div className="font-bold text-gray-900 dark:text-gray-100">
                                {userName || 'Anonymous'}
                            </div>
                            <div className="text-xs">
                                {email || 'No email available'}
                            </div>
                        </div>
                    </div>
                </Dropdown.Item>
                <Dropdown.Item variant="divider" />
                <Dropdown.Item eventKey="Settings" className="px-0">
                    <Link
                        className="flex h-full w-full px-2"
                        to="/account/settings"
                    >
                        <span className="flex gap-2 items-center w-full">
                            <span className="text-xl">
                                <PiSlidersHorizontalDuotone />
                            </span>
                            <span>Settings</span>
                        </span>
                    </Link>
                </Dropdown.Item>
                <Dropdown.Item eventKey="Activity Log" className="px-0">
                    <Link
                        className="flex h-full w-full px-2"
                        to="/account/activity-log"
                    >
                        <span className="flex gap-2 items-center w-full">
                            <span className="text-xl">
                                <PiClockCounterClockwiseDuotone />
                            </span>
                            <span>Activity Log</span>
                        </span>
                    </Link>
                </Dropdown.Item>
                <Dropdown.Item variant="divider" />
                <Dropdown.Item eventKey="Changelog" className="px-0">
                    <Link className="flex h-full w-full px-2" to="/changelog">
                        <span className="flex gap-2 items-center w-full">
                            <span className="text-xl">
                                <PiFileTextDuotone />
                            </span>
                            <span>Changelog</span>
                        </span>
                    </Link>
                </Dropdown.Item>
                <Dropdown.Item variant="divider" />
                <Dropdown.Item
                    eventKey="Preferences"
                    className="gap-2"
                    onClick={openPreferences}
                >
                    <span className="text-xl">
                        <PiPaletteDuotone />
                    </span>
                    <span>Preferences</span>
                </Dropdown.Item>
                <Dropdown.Item variant="divider" />
                <Dropdown.Item
                    eventKey="Sign Out"
                    className="gap-2"
                    onClick={signOut}
                >
                    <span className="text-xl">
                        <PiSignOutDuotone />
                    </span>
                    <span>Sign Out</span>
                </Dropdown.Item>
            </Dropdown>
            <Drawer
                title="Theme Config"
                isOpen={panelExpand}
                placement={direction === 'rtl' ? 'left' : 'right'}
                width={375}
                onClose={closePreferences}
                onRequestClose={closePreferences}
            >
                <SidePanelContent callBackClose={closePreferences} />
            </Drawer>
        </>
    )
}

const UserDropdown = withHeaderItem(_UserDropdown)

export default UserDropdown
