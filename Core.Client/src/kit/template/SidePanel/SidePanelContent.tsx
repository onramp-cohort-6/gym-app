import ThemeConfigurator from '@/kit/template/ThemeConfigurator'
import type { ThemeConfiguratorProps } from '@/kit/template/ThemeConfigurator'

export type SidePanelContentProps = ThemeConfiguratorProps

const SidePanelContent = (props: SidePanelContentProps) => {
    return <ThemeConfigurator {...props} />
}

export default SidePanelContent
