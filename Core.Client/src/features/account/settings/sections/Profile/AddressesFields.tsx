import { useState, useEffect, useCallback } from 'react'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import Select from '@/kit/ui/Select'
import Tooltip from '@/kit/ui/Tooltip'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetAddresses,
    apiAddAddress,
    apiUpdateAddress,
    apiDeleteAddress,
} from '@/infrastructure/api/accountAddressApi'
import {
    countryNameOptions,
    filterCountryOption,
    formatCountryOptionLabel,
    DEFAULT_COUNTRY_NAME,
} from '@/utils/countrySelect'
import {
    PiPlusDuotone,
    PiTrashDuotone,
    PiMapPinDuotone,
    PiPencilDuotone,
    PiCheckDuotone,
    PiXDuotone,
} from 'react-icons/pi'
import type { CountryOption } from '@/utils/countrySelect'
import type { IAddress } from '@/domain/interfaces/IAddress'

type Draft = {
    label: string
    street: string
    floor: string
    city: string
    postalCode: string
    country: string
}

const emptyDraft = (): Draft => ({
    label: '',
    street: '',
    floor: '',
    city: '',
    postalCode: '',
    country: DEFAULT_COUNTRY_NAME,
})

function isDraftComplete(draft: Draft): boolean {
    return Boolean(
        draft.street.trim() && draft.city.trim() && draft.country.trim(),
    )
}

/**
 * Self-service addresses — its own CRUD resource (GET/POST/PUT/DELETE
 * /account/addresses), confirmed against AccountController.cs — NOT nested
 * inside the profile. Mirrors PhoneNumbersFields: each add/edit/delete
 * fires immediately instead of waiting on the Profile form's Save button.
 */
const AddressesFields = () => {
    const [addresses, setAddresses] = useState<IAddress[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [savingKey, setSavingKey] = useState<string | null>(null)
    const [draft, setDraft] = useState<Draft | null>(null)
    const [editingId, setEditingId] = useState<string | null>(null)
    const [editDraft, setEditDraft] = useState<Draft | null>(null)

    const load = useCallback(async () => {
        setIsLoading(true)
        try {
            const res = await apiGetAddresses()
            setAddresses(res.data ?? [])
        } catch (error) {
            showApiErrorToast(error, 'Unable to load addresses')
        } finally {
            setIsLoading(false)
        }
    }, [])

    useEffect(() => {
        load()
    }, [load])

    // Only one blank/unsaved entry is allowed at a time.
    const canAddAnother = draft === null

    const startAdd = () => {
        if (!canAddAnother) return
        setDraft(emptyDraft())
    }

    const cancelAdd = () => setDraft(null)

    const toDto = (d: Draft) => ({
        label: d.label || undefined,
        street: d.street,
        floor: d.floor || null,
        city: d.city,
        postalCode: d.postalCode || undefined,
        country: d.country,
    })

    const saveNew = async () => {
        if (!draft || !isDraftComplete(draft)) return
        setSavingKey('new')
        try {
            await apiAddAddress(toDto(draft))
            // The add endpoint answers with the new id only, not the saved record: reload the list so the
            // new entry shows every field (label, street, city...) exactly as stored.
            await load()
            setDraft(null)
            toast.push(<Notification title="Address added" type="success" />, {
                placement: 'top-center',
            })
        } catch (error) {
            showApiErrorToast(error, 'Unable to add address')
        } finally {
            setSavingKey(null)
        }
    }

    const startEdit = (entry: IAddress) => {
        setEditingId(entry.id)
        setEditDraft({
            label: entry.label ?? '',
            street: entry.street,
            floor: entry.floor ?? '',
            city: entry.city,
            postalCode: entry.postalCode ?? '',
            country: entry.country,
        })
    }

    const cancelEdit = () => {
        setEditingId(null)
        setEditDraft(null)
    }

    const saveEdit = async (id: string) => {
        if (!editDraft || !isDraftComplete(editDraft)) return
        setSavingKey(id)
        try {
            await apiUpdateAddress(id, toDto(editDraft))
            setAddresses((prev) =>
                prev.map((a) =>
                    a.id === id
                        ? {
                              ...a,
                              label: editDraft.label,
                              street: editDraft.street,
                              floor: editDraft.floor,
                              city: editDraft.city,
                              postalCode: editDraft.postalCode,
                              country: editDraft.country,
                          }
                        : a,
                ),
            )
            cancelEdit()
        } catch (error) {
            showApiErrorToast(error, 'Unable to update address')
        } finally {
            setSavingKey(null)
        }
    }

    const deleteEntry = async (id: string) => {
        setSavingKey(id)
        try {
            await apiDeleteAddress(id)
            setAddresses((prev) => prev.filter((a) => a.id !== id))
        } catch (error) {
            showApiErrorToast(error, 'Unable to delete address')
        } finally {
            setSavingKey(null)
        }
    }

    // Shared row editor for both the "add new" draft and an existing entry
    // being edited.
    const renderEditableRow = (
        value: Draft,
        onChange: (next: Draft) => void,
        onSave: () => void,
        onCancel: () => void,
        isBusy: boolean,
    ) => (
        <div className="border border-gray-200 dark:border-gray-700 rounded-lg p-4 flex flex-col gap-3">
            <div className="flex items-center justify-between mb-1">
                <Input
                    value={value.label}
                    size="sm"
                    className="max-w-[200px] font-semibold"
                    placeholder="Address name — e.g. Home, Work"
                    onChange={(e) =>
                        onChange({ ...value, label: e.target.value })
                    }
                />
                <div className="flex items-center gap-1">
                    <Tooltip
                        disabled={isDraftComplete(value)}
                        title="Street, city, and country are required"
                    >
                        <Button
                            type="button"
                            size="sm"
                            variant="solid"
                            loading={isBusy}
                            disabled={!isDraftComplete(value)}
                            icon={<PiCheckDuotone />}
                            onClick={onSave}
                        />
                    </Tooltip>
                    <Button
                        type="button"
                        size="sm"
                        variant="plain"
                        disabled={isBusy}
                        icon={<PiXDuotone />}
                        onClick={onCancel}
                    />
                </div>
            </div>
            <div className="grid grid-cols-2 gap-3">
                <Input
                    value={value.street}
                    className="col-span-2"
                    placeholder="Street — 123 Main St"
                    onChange={(e) =>
                        onChange({ ...value, street: e.target.value })
                    }
                />
                <Input
                    value={value.floor}
                    placeholder="Floor / Apt"
                    onChange={(e) =>
                        onChange({ ...value, floor: e.target.value })
                    }
                />
                <Input
                    value={value.city}
                    placeholder="City — New York"
                    onChange={(e) =>
                        onChange({ ...value, city: e.target.value })
                    }
                />
                <Input
                    value={value.postalCode}
                    placeholder="Postal Code (optional)"
                    onChange={(e) =>
                        onChange({ ...value, postalCode: e.target.value })
                    }
                />
                <Select<CountryOption>
                    isSearchable
                    options={countryNameOptions}
                    value={
                        countryNameOptions.find(
                            (o) => o.value === value.country,
                        ) ?? null
                    }
                    filterOption={filterCountryOption}
                    formatOptionLabel={formatCountryOptionLabel}
                    onChange={(opt) => {
                        if (opt) onChange({ ...value, country: opt.value })
                    }}
                />
            </div>
        </div>
    )

    return (
        <AdaptiveCard>
            <div className="flex items-center justify-between mb-4">
                <div className="flex items-center gap-2">
                    <PiMapPinDuotone className="text-lg text-gray-500" />
                    <h5>Addresses</h5>
                </div>
                <Tooltip
                    disabled={canAddAnother}
                    title="Save or cancel the address below before adding another"
                >
                    <Button
                        type="button"
                        size="sm"
                        variant="default"
                        disabled={!canAddAnother}
                        icon={<PiPlusDuotone />}
                        onClick={startAdd}
                    >
                        Add Address
                    </Button>
                </Tooltip>
            </div>

            {!isLoading && addresses.length === 0 && !draft && (
                <p className="text-sm text-gray-400 text-center py-4">
                    No addresses yet. Click &quot;Add Address&quot; to add one.
                </p>
            )}

            <div className="flex flex-col gap-6">
                {addresses.map((entry) => {
                    const isBusy = savingKey === entry.id

                    if (editingId === entry.id && editDraft) {
                        return (
                            <div key={entry.id}>
                                {renderEditableRow(
                                    editDraft,
                                    setEditDraft,
                                    () => saveEdit(entry.id),
                                    cancelEdit,
                                    isBusy,
                                )}
                            </div>
                        )
                    }

                    return (
                        <div
                            key={entry.id}
                            className="border border-gray-200 dark:border-gray-700 rounded-lg p-4 flex items-start justify-between gap-3"
                        >
                            <div>
                                <p className="font-semibold text-sm">
                                    {entry.label || (
                                        <span className="text-gray-400 italic">
                                            —
                                        </span>
                                    )}
                                </p>
                                <p className="text-sm text-gray-500">
                                    {entry.street}
                                    {entry.floor
                                        ? `, ${entry.floor}`
                                        : ''}, {entry.city}
                                    {entry.postalCode
                                        ? ` ${entry.postalCode}`
                                        : ''}
                                    , {entry.country}
                                </p>
                            </div>
                            <div className="flex items-center gap-1 shrink-0">
                                <Button
                                    type="button"
                                    size="sm"
                                    variant="plain"
                                    icon={<PiPencilDuotone />}
                                    onClick={() => startEdit(entry)}
                                />
                                <Button
                                    type="button"
                                    size="sm"
                                    variant="plain"
                                    loading={isBusy}
                                    icon={<PiTrashDuotone />}
                                    customColorClass={() =>
                                        'text-red-400 hover:text-red-600 hover:bg-red-50'
                                    }
                                    onClick={() => deleteEntry(entry.id)}
                                />
                            </div>
                        </div>
                    )
                })}

                {draft &&
                    renderEditableRow(
                        draft,
                        setDraft,
                        saveNew,
                        cancelAdd,
                        savingKey === 'new',
                    )}
            </div>
        </AdaptiveCard>
    )
}

export default AddressesFields
