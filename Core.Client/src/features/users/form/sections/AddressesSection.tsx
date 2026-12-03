import {
    useFormContext,
    useFieldArray,
    useWatch,
    Controller,
} from 'react-hook-form'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import Select from '@/kit/ui/Select'
import Tooltip from '@/kit/ui/Tooltip'
import { FormItem } from '@/kit/ui/Form'
import { PiPlusDuotone, PiTrashDuotone, PiMapPinDuotone } from 'react-icons/pi'
import {
    countryNameOptions,
    filterCountryOption,
    formatCountryOptionLabel,
    DEFAULT_COUNTRY_NAME,
} from '@/utils/countrySelect'
import type { CountryOption } from '@/utils/countrySelect'
import type { UserEditFormValues } from '../UserForm'

// Required fields per the backend's Addresses table (label/floor/postalCode are optional there).
function isAddressComplete(
    address:
        | {
              street?: string
              city?: string
              country?: string
          }
        | undefined,
): boolean {
    if (!address) return false
    return Boolean(
        address.street?.trim() &&
        address.city?.trim() &&
        address.country?.trim(),
    )
}

const AddressesSection = () => {
    const {
        register,
        control,
        formState: { errors },
    } = useFormContext<UserEditFormValues>()

    const { fields, append, remove } = useFieldArray({
        control,
        name: 'addresses',
    })

    // Live values (not `errors`, which only populates after a validation
    // pass) — used purely to decide whether a new blank row is allowed yet.
    const watchedAddresses = useWatch({ control, name: 'addresses' })
    const canAddAnother =
        fields.length === 0 ||
        isAddressComplete(watchedAddresses?.[fields.length - 1])

    const addAddress = () => {
        if (!canAddAnother) return
        append({
            id: String(Date.now()),
            label: '',
            street: '',
            floor: '',
            city: '',
            postalCode: '',
            country: DEFAULT_COUNTRY_NAME,
        })
    }

    return (
        <AdaptiveCard>
            <div className="flex items-center justify-between mb-4">
                <div className="flex items-center gap-2">
                    <PiMapPinDuotone className="text-lg text-gray-500" />
                    <h5>Addresses</h5>
                </div>
                <Tooltip
                    disabled={canAddAnother}
                    title="Finish filling in the address above before adding another"
                >
                    <Button
                        type="button"
                        size="sm"
                        variant="default"
                        disabled={!canAddAnother}
                        icon={<PiPlusDuotone />}
                        onClick={addAddress}
                    >
                        Add Address
                    </Button>
                </Tooltip>
            </div>

            {fields.length === 0 && (
                <p className="text-sm text-gray-400 text-center py-4">
                    No addresses yet. Click &quot;Add Address&quot; to add one.
                </p>
            )}

            <div className="flex flex-col gap-6">
                {fields.map((field, index) => {
                    const addrErrors = errors.addresses?.[index]
                    return (
                        <div
                            key={field.id}
                            className="border border-gray-200 dark:border-gray-700 rounded-lg p-4 flex flex-col gap-3"
                        >
                            <div className="flex items-center justify-between mb-1">
                                <Input
                                    {...register(`addresses.${index}.label`)}
                                    size="sm"
                                    className="max-w-[200px] font-semibold"
                                    placeholder="Address name — e.g. Home, Work"
                                />
                                <Button
                                    type="button"
                                    size="sm"
                                    variant="plain"
                                    icon={<PiTrashDuotone />}
                                    customColorClass={() =>
                                        'text-red-400 hover:text-red-600 hover:bg-red-50'
                                    }
                                    onClick={() => remove(index)}
                                />
                            </div>

                            <div className="grid grid-cols-2 gap-3">
                                <FormItem
                                    label="Street"
                                    className="col-span-2"
                                    invalid={!!addrErrors?.street}
                                    errorMessage={addrErrors?.street?.message}
                                >
                                    <Input
                                        {...register(
                                            `addresses.${index}.street`,
                                        )}
                                        placeholder="123 Main St"
                                    />
                                </FormItem>
                                <FormItem label="Floor / Apt">
                                    <Input
                                        {...register(
                                            `addresses.${index}.floor`,
                                        )}
                                        placeholder="Floor 3, Apt 4B"
                                    />
                                </FormItem>
                                <FormItem
                                    label="City"
                                    invalid={!!addrErrors?.city}
                                    errorMessage={addrErrors?.city?.message}
                                >
                                    <Input
                                        {...register(`addresses.${index}.city`)}
                                        placeholder="New York"
                                    />
                                </FormItem>
                                <FormItem label="Postal Code (optional)">
                                    <Input
                                        {...register(
                                            `addresses.${index}.postalCode`,
                                        )}
                                        placeholder="10001"
                                    />
                                </FormItem>
                                <FormItem
                                    label="Country"
                                    invalid={!!addrErrors?.country}
                                    errorMessage={addrErrors?.country?.message}
                                >
                                    <Controller
                                        name={`addresses.${index}.country`}
                                        control={control}
                                        render={({ field: countryField }) => (
                                            <Select<CountryOption>
                                                isSearchable
                                                options={countryNameOptions}
                                                value={
                                                    countryNameOptions.find(
                                                        (o) =>
                                                            o.value ===
                                                            countryField.value,
                                                    ) ?? null
                                                }
                                                filterOption={
                                                    filterCountryOption
                                                }
                                                formatOptionLabel={
                                                    formatCountryOptionLabel
                                                }
                                                onChange={(opt) => {
                                                    if (opt) {
                                                        countryField.onChange(
                                                            opt.value,
                                                        )
                                                    }
                                                }}
                                            />
                                        )}
                                    />
                                </FormItem>
                            </div>
                        </div>
                    )
                })}
            </div>
        </AdaptiveCard>
    )
}

export default AddressesSection
