/** US dollars with up to 4 decimals: a single request costs a fraction of a cent. */
export const money = (value: number): string =>
    new Intl.NumberFormat(undefined, {
        style: 'currency',
        currency: 'USD',
        minimumFractionDigits: 2,
        maximumFractionDigits: 4,
    }).format(value)
