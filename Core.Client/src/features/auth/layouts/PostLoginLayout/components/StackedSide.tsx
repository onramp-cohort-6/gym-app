import StackedSideNav from '@/kit/template/StackedSideNav'
import Header from '@/kit/template/Header'
import MobileNav from '@/kit/template/MobileNav'
import UserProfileDropdown from '@/kit/template/UserProfileDropdown'
import WorkspaceSwitcher from '@/features/workspace-switcher'
import LayoutBase from '@/kit/template/LayoutBase'
import useResponsive from '@/kit/hooks/useResponsive'
import { LAYOUT_STACKED_SIDE } from '@/domain/constants/theme.constant'
import type { CommonProps } from '@/kit/types/common'

const StackedSide = ({ children }: CommonProps) => {
    const { larger, smaller } = useResponsive()

    return (
        <LayoutBase
            type={LAYOUT_STACKED_SIDE}
            className="app-layout-stacked-side flex flex-auto flex-col"
        >
            <div className="flex flex-auto min-w-0">
                {larger.lg && <StackedSideNav />}
                <div className="flex flex-col flex-auto min-h-screen min-w-0 relative w-full">
                    <Header
                        className="shadow-sm dark:shadow-2xl"
                        headerStart={<>{smaller.lg && <MobileNav />}</>}
                        headerEnd={
                            <>
                                <WorkspaceSwitcher />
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

export default StackedSide
