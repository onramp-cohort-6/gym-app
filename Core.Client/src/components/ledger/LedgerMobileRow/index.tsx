import type { LedgerMobileRowProps } from './interfaces'
import useLedgerMobileRow from './hooks'

import './styles/index.css'

export type { LedgerMobileRowProps } from './interfaces'

/** One compact phone-list row — ≥56px tap target, pressed state, truncated
 *  labels. Renders as a full-width button when `onClick` is provided, a plain
 *  div otherwise. */
export default function LedgerMobileRow(props: LedgerMobileRowProps) {
    const {
        leading,
        primary,
        secondary,
        trailing,
        trailingCaption,
        onClick,
        className,
    } = props

    const content = (
        <>
            {leading && <span className="shrink-0">{leading}</span>}
            <span className="min-w-0 flex-1">
                <span className="block line-clamp-2 text-sm font-medium text-gray-900 dark:text-gray-100">
                    {primary}
                </span>
                {secondary && (
                    <span className="block line-clamp-2 text-xs text-gray-500 dark:text-gray-400">
                        {secondary}
                    </span>
                )}
            </span>
            {(trailing || trailingCaption) && (
                <span className="ms-3 shrink-0 text-end">
                    {trailing && (
                        <span className="block text-sm font-semibold tabular-nums">
                            {trailing}
                        </span>
                    )}
                    {trailingCaption && (
                        <span className="block text-xs text-gray-500 dark:text-gray-400">
                            {trailingCaption}
                        </span>
                    )}
                </span>
            )}
        </>
    )

    const { rowClass } = useLedgerMobileRow({ onClick, className })

    if (!onClick) {
        return <div className={rowClass}>{content}</div>
    }

    return (
        <button type="button" className={rowClass} onClick={onClick}>
            {content}
        </button>
    )
}
