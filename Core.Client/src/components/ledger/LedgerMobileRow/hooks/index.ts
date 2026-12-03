import classNames from 'classnames'
import type { LedgerMobileRowProps } from '../interfaces'

/** Row class — one place for the tap-target height, pressed/focus state
 *  and the caller's extra classes. */
export default function useLedgerMobileRow(
    props: Pick<LedgerMobileRowProps, 'onClick' | 'className'>,
) {
    const rowClass = classNames(
        'flex min-h-14 w-full items-center gap-3 border-b border-gray-100 px-4 py-3 text-start last:border-0 dark:border-gray-800',
        props.onClick &&
            'transition-colors active:bg-gray-50 dark:active:bg-gray-700/50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-primary',
        props.className,
    )
    return { rowClass }
}
