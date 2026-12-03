/** The shared pill look for every compact ledger control — a 44px tap
 *  target on phones (plan §9), 32px on md+. LedgerPageHeader's desktop
 *  action buttons take the same numbers through the kit Button's
 *  size="xs" + shape="circle" (and LEDGER_CHIP_TONE for the default
 *  variant), so the whole header controls row reads as one group. */
export const LEDGER_CHIP_BASE =
    'inline-flex min-h-11 shrink-0 items-center gap-1.5 rounded-full border px-3 text-xs font-medium transition-colors md:min-h-8'

export const LEDGER_CHIP_TONE =
    'border-gray-200 bg-white text-gray-700 hover:border-gray-300 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200 dark:hover:border-gray-600'
