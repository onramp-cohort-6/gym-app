/** Group-label bookkeeping — returns the label for a row only when it
 *  differs from the previous row's, so headers print once per group. */
export default function useLedgerMobileList() {
    return {
        showGroupLabel: (label: string | null, prev: string | null) =>
            label !== null && label !== prev,
    }
}
