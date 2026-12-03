import classNames from 'classnames'
import Drawer from '@/kit/ui/Drawer'
import i18n from '@/locales'
import useLedgerSheet from './hooks'
import { PiXBold } from 'react-icons/pi'
import type { CSSProperties } from 'react'
import type { LedgerSheetProps } from './interfaces'

import './styles/index.css'
import '@/components/ledger/styles/phone.css'

export type { LedgerSheetProps } from './interfaces'

/** Mobile-oriented wrapper around the kit Drawer: a bottom sheet with a
 *  drag-handle look, own sticky header and safe-area padding on phones, a
 *  right-side drawer on larger screens. The body scrolls while the optional
 *  footer stays pinned — so Save stays reachable above the keyboard.
 *  `height="auto"` sheets size to their content up to `maxHeight`; on
 *  640–767px (large-phone landscape / small tablet) every bottom sheet is
 *  width-capped and centred by the CSS below. */
export default function LedgerSheet(props: LedgerSheetProps) {
    const {
        isOpen,
        onClose,
        title,
        children,
        footer,
        width = 520,
        height = '90dvh',
        maxHeight = '90dvh',
        bodyClass,
        footerClass,
    } = props
    const { isPhone, scrollFocusedIntoView } = useLedgerSheet()
    const autoHeight = isPhone && height === 'auto'

    return (
        <Drawer
            isOpen={isOpen}
            placement={isPhone ? 'bottom' : 'right'}
            width={isPhone ? '100%' : width}
            height={isPhone ? (autoHeight ? maxHeight : height) : undefined}
            title={isPhone ? undefined : title}
            closable={!isPhone}
            bodyClass={classNames(isPhone && 'ledger-sheet-body', bodyClass)}
            footer={footer}
            footerClass={classNames(
                isPhone && 'ledger-sheet-footer',
                footerClass,
            )}
            className={classNames(
                isPhone && 'ledger-sheet',
                autoHeight && 'ledger-sheet-auto',
            )}
            style={
                autoHeight
                    ? {
                          content: {
                              '--ledger-sheet-max-h': maxHeight,
                          } as CSSProperties,
                      }
                    : undefined
            }
            onClose={onClose}
            onRequestClose={onClose}
        >
            {isPhone && (
                <div className="ledger-sheet-head">
                    <span
                        aria-hidden
                        className="mx-auto mb-2 block h-1.5 w-10 rounded-full bg-gray-300 dark:bg-gray-600"
                    />
                    <div className="flex items-center justify-between gap-3">
                        {typeof title === 'string' ? (
                            <h4 className="min-w-0 truncate">{title}</h4>
                        ) : (
                            <span className="min-w-0 flex-1">{title}</span>
                        )}
                        <button
                            type="button"
                            aria-label={i18n.t('ledger.components.close')}
                            className="ledger-sheet-close"
                            onClick={onClose}
                        >
                            <PiXBold />
                        </button>
                    </div>
                </div>
            )}
            <div onFocusCapture={isPhone ? scrollFocusedIntoView : undefined}>
                {children}
            </div>
        </Drawer>
    )
}
