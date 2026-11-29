import classNames from 'classnames'
import { APP_NAME } from '@/domain/constants/app.constant'
import type { CommonProps } from '@/kit/types/common'

interface LogoProps extends CommonProps {
    type?: 'full' | 'streamline'
    mode?: 'light' | 'dark'
    imgClass?: string
    logoWidth?: number | string
}

const LogoMark = ({ size = 38 }: { size?: number }) => (
    <svg
        width={size}
        height={size}
        viewBox="0 0 32 32"
        fill="none"
        xmlns="http://www.w3.org/2000/svg"
        aria-hidden="true"
        style={{ flexShrink: 0 }}
    >
        {/* Main panel — top-left, full primary */}
        <rect x="1" y="1" width="13" height="19" rx="3" fill="var(--primary)" />
        {/* Header panel — top-right */}
        <rect x="16" y="1" width="15" height="8" rx="3" fill="var(--primary)" fillOpacity={0.6} />
        {/* Content panel — bottom-right */}
        <rect x="16" y="11" width="15" height="20" rx="3" fill="var(--primary)" fillOpacity={0.32} />
        {/* Footer panel — bottom-left */}
        <rect x="1" y="22" width="13" height="9" rx="3" fill="var(--primary)" fillOpacity={0.18} />
    </svg>
)

const Logo = (props: LogoProps) => {
    const {
        type = 'full',
        mode = 'light',
        className,
        imgClass,
        style,
        logoWidth = 'auto',
    } = props

    const textColor = mode === 'dark' ? 'text-white' : 'text-gray-900'
    const iconSize = type === 'streamline' ? 30 : 38

    return (
        <div
            className={classNames('logo', className)}
            style={{
                ...style,
                ...{ width: logoWidth },
            }}
        >
            <div className={classNames('flex items-center gap-2.5', imgClass)}>
                <LogoMark size={iconSize} />
                {type === 'full' && (
                    <div
                        className={classNames(
                            'text-xl font-bold tracking-wide',
                            textColor,
                        )}
                    >
                        {APP_NAME}
                    </div>
                )}
            </div>
        </div>
    )
}

export default Logo
