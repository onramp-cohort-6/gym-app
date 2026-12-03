import classNames from 'classnames'
import { PiCaretDownBold, PiXBold } from 'react-icons/pi'
import { LEDGER_CHIP_BASE, LEDGER_CHIP_TONE } from './hooks'
import type { LedgerChipProps } from './interfaces'
import i18n from '@/locales'

export type { LedgerChipProps } from './interfaces'

/** The small pill button every compact ledger control is built from —
 *  currency chip, period chip, filter chip, removable active-filter chip.
 *  RTL-safe by construction (flex + logical spacing). */
export default function LedgerChip(props: LedgerChipProps) {
    const {
        label,
        icon,
        caret,
        badge,
        selected,
        disabled,
        onClick,
        className,
        onRemove,
    } = props

    const cls = classNames(
        LEDGER_CHIP_BASE,
        selected
            ? 'border-primary/50 bg-primary/10 text-primary'
            : LEDGER_CHIP_TONE,
        disabled && 'cursor-not-allowed opacity-50',
        className,
    )

    const body = (
        <>
            {icon && <span aria-hidden>{icon}</span>}
            <span className="max-w-40 truncate">{label}</span>
            {badge}
            {caret && <PiCaretDownBold aria-hidden className="text-[10px]" />}
        </>
    )

    if (onRemove) {
        return (
            <span className={cls}>
                {body}
                <button
                    type="button"
                    aria-label={i18n.t('ledger.components.removeFilter')}
                    className="-me-1 flex h-11 w-11 items-center justify-center rounded-full text-gray-400 hover:text-gray-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary md:h-5 md:w-5 dark:hover:text-gray-200"
                    onClick={(e) => {
                        e.stopPropagation()
                        onRemove()
                    }}
                >
                    <PiXBold />
                </button>
            </span>
        )
    }

    return (
        <button
            type="button"
            disabled={disabled}
            aria-pressed={selected}
            className={cls}
            onClick={onClick}
        >
            {body}
        </button>
    )
}
