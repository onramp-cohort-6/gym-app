import classNames from 'classnames'
import { Card, Skeleton } from '@/kit/ui'
import CountUp from '../CountUp'
import LedgerInfoTip from '../LedgerInfoTip'
import useIsPhone from '@/hooks/useIsPhone'
import {
    COMPACT_VALUE_LENGTH,
    deltaPresentation,
    formatStatValue,
    formatStatValueCompact,
    toneChipClass,
} from './hooks'
import type { LedgerStatCardProps } from './interfaces'

import './styles/index.css'

export type { LedgerStatCardProps } from './interfaces'

/** Compact stat card: tinted icon chip, label, count-up value, optional delta
 *  and caption. Wraps the kit Card; hover lift is switched off under
 *  prefers-reduced-motion. `tooltip` renders as the shared LedgerInfoTip (i);
 *  `isEmpty` hides the whole card on phones only (decision G — desktop keeps
 *  showing the unavailable stat as "—").
 *  §2.2b phone layout (<md): stacked — a 28px icon top-left with the (i)
 *  pinned top-right, the label wrapping to at most 2 lines (sentence case,
 *  `shortLabel` when supplied), a full-width value that shrinks via clamp then
 *  falls back to compact format ("$5.6K", full value in the (i)), and a
 *  one-line delta/caption. Desktop (md+) keeps the original icon-beside-text
 *  layout. */
export default function LedgerStatCard(props: LedgerStatCardProps) {
    const {
        label,
        shortLabel,
        value,
        currencyCode = 'USD',
        format = 'currency',
        tone,
        icon,
        valueText,
        caption,
        delta,
        loading,
        tooltip,
        isEmpty,
        onPress,
    } = props
    const isPhone = useIsPhone()
    const deltaView = delta ? deltaPresentation(delta) : null

    if (isPhone && !loading && (isEmpty ?? value === null)) return null

    const displayLabel = isPhone && shortLabel ? shortLabel : label
    const fullValue =
        !loading && value !== null && valueText === undefined
            ? formatStatValue(value, format, currencyCode)
            : null
    const compact =
        isPhone && fullValue !== null && fullValue.length > COMPACT_VALUE_LENGTH
    const tipContent =
        compact && fullValue !== null ? (
            <>
                <div className="mb-1 font-semibold tabular-nums" dir="ltr">
                    {fullValue}
                </div>
                {tooltip}
            </>
        ) : (
            tooltip
        )

    // The (i) is a real button — keep its taps and keyboard activation from
    // reaching a tappable card.
    const stopTip = (e: React.SyntheticEvent) => e.stopPropagation()

    const cardProps = onPress
        ? {
              role: 'button' as const,
              tabIndex: 0,
              onClick: onPress,
              onKeyDown: (e: React.KeyboardEvent<HTMLDivElement>) => {
                  if (
                      e.currentTarget === e.target &&
                      (e.key === 'Enter' || e.key === ' ')
                  ) {
                      e.preventDefault()
                      onPress()
                  }
              },
          }
        : {}

    return (
        <Card
            className={classNames(
                'h-full transition-[transform,box-shadow] duration-200 hover:-translate-y-0.5 hover:shadow-md motion-reduce:transition-none motion-reduce:hover:translate-y-0',
                onPress &&
                    'cursor-pointer select-none active:scale-[0.98] motion-reduce:active:scale-100',
            )}
            bodyClass="p-4"
            {...cardProps}
        >
            <div className="flex flex-col gap-1.5 md:flex-row md:items-start md:gap-3">
                <div className="flex items-center justify-between md:contents">
                    {loading ? (
                        <Skeleton className="h-7 w-7 rounded-lg md:h-9 md:w-9" />
                    ) : (
                        <span
                            aria-hidden
                            className={classNames(
                                'flex h-7 w-7 shrink-0 items-center justify-center rounded-lg text-base md:h-9 md:w-9 md:text-lg',
                                toneChipClass[tone],
                            )}
                        >
                            {icon}
                        </span>
                    )}
                    {tipContent && (
                        <span
                            className="ledger-stat-tip md:hidden"
                            onClick={stopTip}
                            onKeyDown={stopTip}
                        >
                            <LedgerInfoTip content={tipContent} />
                        </span>
                    )}
                </div>
                <div className="min-w-0 flex-1">
                    <div className="flex items-start gap-1">
                        {loading ? (
                            <Skeleton height={13} className="w-2/3" />
                        ) : (
                            <>
                                <span className="min-w-0 text-[13px] leading-snug text-gray-500 line-clamp-2 dark:text-gray-400 md:truncate md:text-[11px] md:uppercase md:tracking-wide">
                                    {displayLabel}
                                </span>
                                {tipContent && (
                                    <span
                                        className="hidden shrink-0 md:inline-flex"
                                        onClick={stopTip}
                                        onKeyDown={stopTip}
                                    >
                                        <LedgerInfoTip content={tipContent} />
                                    </span>
                                )}
                            </>
                        )}
                    </div>
                    <div
                        className="ledger-stat-value mt-1 font-semibold tabular-nums md:text-xl"
                        dir="ltr"
                        title={compact ? (fullValue ?? undefined) : undefined}
                    >
                        {loading ? (
                            <Skeleton height={26} className="mt-1 w-1/2" />
                        ) : valueText !== undefined ? (
                            valueText
                        ) : value === null ? (
                            '—'
                        ) : (
                            <CountUp
                                value={value}
                                className={
                                    format === 'currency' && value < 0
                                        ? 'text-rose-600 dark:text-rose-400'
                                        : undefined
                                }
                                format={(n) =>
                                    compact
                                        ? formatStatValueCompact(
                                              n,
                                              format,
                                              currencyCode,
                                          )
                                        : formatStatValue(
                                              n,
                                              format,
                                              currencyCode,
                                          )
                                }
                            />
                        )}
                    </div>
                    {!loading && (deltaView || caption) && (
                        <div className="mt-1 flex items-center gap-x-2 whitespace-nowrap text-xs text-gray-500 dark:text-gray-400">
                            {deltaView && (
                                <span
                                    className={classNames(
                                        'shrink-0 font-medium',
                                        deltaView.className,
                                    )}
                                >
                                    {deltaView.arrow} {deltaView.text}
                                </span>
                            )}
                            {caption && (
                                <span className="truncate">{caption}</span>
                            )}
                        </div>
                    )}
                </div>
            </div>
        </Card>
    )
}
