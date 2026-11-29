import ConfigProvider from '@/kit/ui/ConfigProvider'
import { themeConfig } from '@/kit/configs/theme.config'
import useDarkMode from '@/kit/hooks/useDarkMode'
import useThemeSchema from '@/kit/hooks/useThemeSchema'
import useLocale from '@/kit/hooks/useLocale'
import useDirection from '@/kit/hooks/useDirection'
import { MODE_DARK, MODE_LIGHT } from '@/domain/constants/theme.constant'
import type { CommonProps } from '@/kit/types/common'

const Theme = (props: CommonProps) => {
    useThemeSchema()
    const [isDarkMode] = useDarkMode()
    const [direction] = useDirection()

    const { locale } = useLocale()

    return (
        <ConfigProvider
            value={{
                locale: locale,
                ...themeConfig,
                direction,
                mode: isDarkMode ? MODE_DARK : MODE_LIGHT,
            }}
        >
            {props.children}
        </ConfigProvider>
    )
}

export default Theme
