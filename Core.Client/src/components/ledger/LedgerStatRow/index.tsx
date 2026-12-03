import { Children, isValidElement } from 'react'
import classNames from 'classnames'
import { motion, useReducedMotion } from 'framer-motion'
import useIsPhone from '@/hooks/useIsPhone'
import { columnsClass, itemVariants, rowVariants } from './hooks'
import type { LedgerStatCardProps } from '../LedgerStatCard'
import type { LedgerStatRowProps } from './interfaces'

import './styles/index.css'

export type { LedgerStatRowProps } from './interfaces'

/** Responsive grid of LedgerStatCards with a staggered entrance (skipped under
 *  prefers-reduced-motion). Falsy children are dropped, so cards can be
 *  rendered conditionally. §2.2b: `auto-rows-fr` keeps every card in a row the
 *  same height, and a container query drops to one column when a card would
 *  come out under ~150px (320px-class phones and very narrow panes). */
export default function LedgerStatRow(props: LedgerStatRowProps) {
    const { children, columns = 4 } = props
    const reduceMotion = useReducedMotion()
    const isPhone = useIsPhone()
    const className = classNames(
        'ledger-stat-row-grid grid auto-rows-fr grid-cols-2 gap-3 md:grid-cols-3',
        columnsClass[columns],
    )
    // A card that will render null on phones (its isEmpty rule) must not leave
    // its grid-cell wrapper behind — mirror the rule here and drop it.
    const items = Children.toArray(children).filter((child) => {
        if (!isPhone || !isValidElement(child)) return true
        const p = child.props as Partial<LedgerStatCardProps>
        if (typeof p.value === 'undefined') return true
        if (p.loading) return true
        return !(p.isEmpty ?? p.value === null)
    })

    return (
        <div className="ledger-stat-row-ct">
            {reduceMotion ? (
                <div className={className}>{items}</div>
            ) : (
                <motion.div
                    className={className}
                    variants={rowVariants}
                    initial="hidden"
                    animate="show"
                >
                    {items.map((child, index) => (
                        <motion.div
                            key={index}
                            className="h-full min-w-0"
                            variants={itemVariants}
                        >
                            {child}
                        </motion.div>
                    ))}
                </motion.div>
            )}
        </div>
    )
}
