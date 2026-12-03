import { countryList } from '@/domain/constants/countries.constant'
import type { FilterOptionOption } from 'react-select'

export type CountryOption = {
    value: string
    label: string
    countryCode: string
}

export const flagSrc = (countryCode: string) =>
    `/img/countries/${countryCode}.png`

/** One entry per country, value = dial code (e.g. "+961") — for phone dial-code pickers. */
export const dialCodeOptions: CountryOption[] = countryList.map((c) => ({
    value: c.dialCode.replace(/\s+/g, ''),
    label: c.label,
    countryCode: c.value,
}))

/** One entry per country, value = country name (e.g. "Lebanon") — for plain "which country" pickers. */
export const countryNameOptions: CountryOption[] = countryList.map((c) => ({
    value: c.label,
    label: c.label,
    countryCode: c.value,
}))

export const DEFAULT_DIAL_CODE =
    dialCodeOptions.find((o) => o.countryCode === 'LB')?.value ?? '+961'

export const DEFAULT_COUNTRY_NAME =
    countryNameOptions.find((o) => o.countryCode === 'LB')?.value ?? 'Lebanon'

/**
 * Matches on the country name ("leban...") or the option's own value — dial
 * code digits ("961"/"+961") for `dialCodeOptions`, the country name itself
 * for `countryNameOptions` — plus the raw ISO code ("lb"). Typing any of
 * those finds the right country.
 */
export function filterCountryOption(
    option: FilterOptionOption<CountryOption>,
    rawInput: string,
) {
    const input = rawInput.trim().toLowerCase()
    if (!input) return true
    const { label, value, countryCode } = option.data
    return (
        label.toLowerCase().includes(input) ||
        value.toLowerCase().replace('+', '').includes(input.replace('+', '')) ||
        countryCode.toLowerCase() === input
    )
}

/** Flag + country name, plus the option's own value on the right when it differs from the name (dial code selects). */
export function formatCountryOptionLabel(option: CountryOption) {
    return (
        <span className="flex items-center gap-2">
            <img
                src={flagSrc(option.countryCode)}
                alt=""
                className="w-5 h-[15px] object-cover rounded-[2px] shrink-0"
            />
            <span className="truncate">{option.label}</span>
            {option.value !== option.label && (
                <span className="text-gray-400 ml-auto">{option.value}</span>
            )}
        </span>
    )
}
