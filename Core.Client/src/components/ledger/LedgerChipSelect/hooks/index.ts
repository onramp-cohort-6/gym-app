import { useMemo, useState } from 'react'
import type { LedgerChipSelectProps } from '../interfaces'

/** Option-sheet open state + the selected option. */
export default function useLedgerChipSelect({
    value,
    options,
}: Pick<LedgerChipSelectProps, 'value' | 'options'>) {
    const [open, setOpen] = useState(false)
    const selected = useMemo(
        () => options.find((o) => o.value === value),
        [options, value],
    )
    return { open, setOpen, selected }
}
