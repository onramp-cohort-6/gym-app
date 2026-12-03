import { FloatingPortal } from '@floating-ui/react'
import classNames from 'classnames'
import i18n from '@/locales'
import { TbInfoCircle } from 'react-icons/tb'
import useLedgerInfoTip from './hooks'
import type { LedgerInfoTipProps } from './interfaces'

import './styles/index.css'

export type { LedgerInfoTipProps } from './interfaces'

/** The (i) explainer used by every ledger label (plan §2.1). */
export default function LedgerInfoTip({
    content,
    label,
    className,
}: LedgerInfoTipProps) {
    const { open, refs, floatingStyles, getReferenceProps, getFloatingProps } =
        useLedgerInfoTip()

    return (
        <>
            <button
                ref={refs.setReference}
                type="button"
                aria-label={label ?? i18n.t('ledger.components.moreInfo')}
                className={classNames('ledger-info-tip', className)}
                {...getReferenceProps()}
            >
                <TbInfoCircle aria-hidden />
            </button>
            {open && (
                <FloatingPortal>
                    <div
                        ref={refs.setFloating}
                        style={floatingStyles}
                        className="ledger-info-tip-pop"
                        {...getFloatingProps()}
                    >
                        {content}
                    </div>
                </FloatingPortal>
            )}
        </>
    )
}
