import { HiOutlineInformationCircle } from 'react-icons/hi'
import Tooltip from '@/kit/ui/Tooltip'
import type { InfoTipProps } from './interfaces'

/**
 * Small "i" icon. Hover or keyboard focus shows a description and, optionally,
 * a concrete example of what the control does.
 */
const InfoTip = ({
    description,
    example,
    label = 'More information',
    placement = 'top',
}: InfoTipProps) => (
    <Tooltip
        placement={placement}
        className="max-w-xs whitespace-normal"
        title={
            <span className="block text-start">
                <span className="block">{description}</span>
                {example && (
                    <span className="mt-1 block opacity-80">
                        <strong>Example:</strong> {example}
                    </span>
                )}
            </span>
        }
    >
        <button
            type="button"
            aria-label={label}
            className="inline-flex align-middle text-lg text-gray-400 hover:text-primary focus:text-primary focus:outline-none dark:text-gray-500"
        >
            <HiOutlineInformationCircle />
        </button>
    </Tooltip>
)

export default InfoTip
