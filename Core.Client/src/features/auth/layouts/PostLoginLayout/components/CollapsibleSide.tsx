import SideNav from '@/kit/template/SideNav'
import Header from '@/kit/template/Header'
import SideNavToggle from '@/kit/template/SideNavToggle'
import MobileNav from '@/kit/template/MobileNav'
import UserProfileDropdown from '@/kit/template/UserProfileDropdown'
import WorkspaceSwitcher from '@/features/workspace-switcher'
import LayoutBase from '@/kit/template/LayoutBase'
import useResponsive from '@/kit/hooks/useResponsive'
import { LAYOUT_COLLAPSIBLE_SIDE } from '@/domain/constants/theme.constant'
import type { CommonProps } from '@/kit/types/common'
import Search from '@/kit/template/Search'
import Notification from '@/kit/template/Notification'

const CollapsibleSide = ({ children }: CommonProps) => {
    const { larger, smaller } = useResponsive()

    return (
        <LayoutBase
            type={LAYOUT_COLLAPSIBLE_SIDE}
            className="app-layout-collapsible-side flex flex-auto flex-col"
        >
            <div className="flex flex-auto min-w-0">
                {larger.lg && <SideNav />}
                <div className="flex flex-col flex-auto min-h-screen min-w-0 relative w-full">
                    <Header
                        className="shadow-sm dark:shadow-2xl"
                        headerStart={
                            <>
                                {smaller.lg && <MobileNav />}
                                {larger.lg && <SideNavToggle />}
                                <Search />
                            </>
                        }
                        headerEnd={
                            <>
                                <WorkspaceSwitcher />
                                <Notification />
                                <UserProfileDropdown hoverable={false} />
                            </>
                        }
                    />
                    <div className="h-full flex flex-auto flex-col">
                        {children}
                    </div>
                </div>
            </div>
        </LayoutBase>
    )
}

export default CollapsibleSide
