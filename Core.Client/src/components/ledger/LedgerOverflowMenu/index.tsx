import classNames from 'classnames'
import i18n from '@/locales'
import { Dropdown } from '@/kit/ui'
import LedgerSheet from '../LedgerSheet'
import useLedgerOverflowMenu from './hooks'
import {
    PiCheckBold,
    PiCircleNotchBold,
    PiDotsThreeVerticalBold,
} from 'react-icons/pi'
import type { LedgerOverflowMenuProps } from './interfaces'

export type {
    LedgerOverflowMenuItem,
    LedgerOverflowMenuProps,
} from './interfaces'

const triggerClass =
    'inline-flex h-11 w-11 shrink-0 items-center justify-center rounded-full border border-gray-200 bg-white text-gray-600 transition-colors hover:border-gray-300 hover:text-gray-900 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary md:h-8 md:w-8 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300 dark:hover:text-gray-100'

/** The compact ⋯ menu (plan §2.5): an icon button that opens a
 *  content-height action sheet on phones and a kit Dropdown on desktop. */
export default function LedgerOverflowMenu(props: LedgerOverflowMenuProps) {
    const { items, label, className } = props
    const { disabled, isPhone, open, setOpen } = useLedgerOverflowMenu()

    if (items.length === 0) return null

    if (isPhone) {
        return (
            <>
                <button
                    type="button"
                    aria-label={
                        label ?? i18n.t('ledger.components.moreActions')
                    }
                    className={classNames(triggerClass, className)}
                    onClick={() => setOpen(true)}
                >
                    <PiDotsThreeVerticalBold aria-hidden />
                </button>
                <LedgerSheet
                    isOpen={open}
                    height="auto"
                    title={label ?? i18n.t('ledger.components.moreActions')}
                    onClose={() => setOpen(false)}
                >
                    <div className="flex flex-col">
                        {items.map((item) => (
                            <button
                                key={item.key}
                                type="button"
                                disabled={disabled(item)}
                                className={classNames(
                                    'flex min-h-12 w-full items-center gap-3 border-b border-gray-100 px-1 py-3 text-start text-sm last:border-0 disabled:opacity-40 dark:border-gray-800',
                                    item.danger
                                        ? 'text-rose-600 dark:text-rose-400'
                                        : 'text-gray-700 dark:text-gray-200',
                                )}
                                onClick={() => {
                                    setOpen(false)
                                    item.onClick()
                                }}
                            >
                                {item.icon && (
                                    <span
                                        aria-hidden
                                        className="shrink-0 text-base text-gray-400"
                                    >
                                        {item.icon}
                                    </span>
                                )}
                                <span className="min-w-0 flex-1 truncate">
                                    {item.label}
                                </span>
                                {item.loading && (
                                    <PiCircleNotchBold
                                        aria-hidden
                                        className="shrink-0 animate-spin"
                                    />
                                )}
                                {!item.loading && item.checked && (
                                    <PiCheckBold
                                        aria-hidden
                                        className="shrink-0 text-primary"
                                    />
                                )}
                            </button>
                        ))}
                    </div>
                </LedgerSheet>
            </>
        )
    }

    return (
        <Dropdown
            renderTitle={
                <button
                    type="button"
                    aria-label={
                        label ?? i18n.t('ledger.components.moreActions')
                    }
                    className={classNames(triggerClass, className)}
                >
                    <PiDotsThreeVerticalBold aria-hidden />
                </button>
            }
        >
            {items.map((item) => (
                <Dropdown.Item
                    key={item.key}
                    eventKey={item.key}
                    disabled={disabled(item)}
                    onClick={item.onClick}
                >
                    <span
                        className={classNames(
                            'flex items-center gap-2',
                            item.danger && 'text-red-600',
                        )}
                    >
                        {item.icon && <span aria-hidden>{item.icon}</span>}
                        {item.label}
                        {item.checked && (
                            <PiCheckBold
                                aria-hidden
                                className="ms-auto text-primary"
                            />
                        )}
                    </span>
                </Dropdown.Item>
            ))}
        </Dropdown>
    )
}
