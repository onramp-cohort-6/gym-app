import classNames from 'classnames'
import LedgerChip from '../LedgerChip'
import LedgerSheet from '../LedgerSheet'
import useLedgerChipSelect from './hooks'
import { PiCheckBold } from 'react-icons/pi'
import type { LedgerChipSelectProps } from './interfaces'

export type {
    LedgerChipSelectProps,
    LedgerChipSelectOption,
} from './interfaces'

/** A chip that opens a content-height option sheet — the phone replacement
 *  for a Select. Options render as full-width rows with a trailing check on
 *  the selected one; `children` sits under the list for dependent controls
 *  (last-N-months input on the period chip). */
export default function LedgerChipSelect(props: LedgerChipSelectProps) {
    const {
        value,
        options,
        onChange,
        title,
        chipLabel,
        chipIcon,
        chipClassName,
        children,
    } = props
    const { open, setOpen, selected } = useLedgerChipSelect({ value, options })

    return (
        <>
            <LedgerChip
                caret
                icon={chipIcon}
                label={chipLabel ?? selected?.label ?? value}
                className={chipClassName}
                onClick={() => setOpen(true)}
            />
            <LedgerSheet
                isOpen={open}
                height="auto"
                title={title ?? selected?.label ?? ''}
                onClose={() => setOpen(false)}
            >
                <div className="flex flex-col">
                    {options.map((opt) => (
                        <button
                            key={opt.value}
                            type="button"
                            className={classNames(
                                'flex min-h-12 w-full items-center justify-between gap-3 border-b border-gray-100 px-1 py-3 text-start text-sm last:border-0 dark:border-gray-800',
                                opt.value === value
                                    ? 'font-medium text-primary'
                                    : 'text-gray-700 dark:text-gray-200',
                            )}
                            onClick={() => {
                                onChange(opt.value)
                                if (!opt.keepOpen) setOpen(false)
                            }}
                        >
                            <span className="min-w-0 truncate">
                                {opt.label}
                            </span>
                            {opt.value === value && (
                                <PiCheckBold aria-hidden className="shrink-0" />
                            )}
                        </button>
                    ))}
                    {children}
                </div>
            </LedgerSheet>
        </>
    )
}
