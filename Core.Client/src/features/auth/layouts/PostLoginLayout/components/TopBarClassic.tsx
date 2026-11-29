import Header from '@/kit/template/Header'
import UserProfileDropdown from '@/kit/template/UserProfileDropdown'
import WorkspaceSwitcher from '@/features/workspace-switcher'
import HeaderLogo from '@/kit/template/HeaderLogo'
import MobileNav from '@/kit/template/MobileNav'
import HorizontalNav from '@/kit/template/HorizontalNav'
import LayoutBase from '@/kit/template/LayoutBase'
import useResponsive from '@/kit/hooks/useResponsive'
import { LAYOUT_TOP_BAR_CLASSIC } from '@/domain/constants/theme.constant'
import type { CommonProps } from '@/kit/types/common'

const TopBarClassic = ({ children }: CommonProps) => {
    const { larger, smaller } = useResponsive()

    return (
        <LayoutBase
            type={LAYOUT_TOP_BAR_CLASSIC}
            className="app-layout-top-bar-classic flex flex-auto flex-col min-h-screen"
        >
            <div className="flex flex-auto min-w-0">
                <div className="flex flex-col flex-auto min-h-screen min-w-0 relative w-full">
                    <Header
                        container
                        className="shadow-sm dark:shadow-2xl"
                        headerStart={
                            <>
                                {smaller.lg && <MobileNav />}
                                <HeaderLogo />
                            </>
                        }
                        headerMiddle={<>{larger.lg && <HorizontalNav />}</>}
                        headerEnd={
                            <>
                                <WorkspaceSwitcher />
                                <UserProfileDropdown hoverable={false} />
                            </>
                        }
                    />
                    {children}
                </div>
            </div>
        </LayoutBase>
    )
}

export default TopBarClassic
