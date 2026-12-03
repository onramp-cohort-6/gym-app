import { useState, useEffect, useCallback } from 'react'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import Select from '@/kit/ui/Select'
import Tooltip from '@/kit/ui/Tooltip'
import Tag from '@/kit/ui/Tag'
import { ComingSoonBadge } from '@/components/ComingSoon'
import { useMePolicy } from '@/hooks/useMePolicy'
import PhoneConfirm from './PhoneConfirm'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import {
    apiGetPhoneNumbers,
    apiAddPhoneNumber,
    apiUpdatePhoneNumber,
    apiDeletePhoneNumber,
} from '@/infrastructure/api/phoneNumberApi'
import {
    dialCodeOptions,
    filterCountryOption,
    formatCountryOptionLabel,
    DEFAULT_DIAL_CODE,
} from '@/utils/countrySelect'
import {
    PiPlusDuotone,
    PiTrashDuotone,
    PiPhoneDuotone,
    PiPencilDuotone,
    PiCheckDuotone,
    PiXDuotone,
} from 'react-icons/pi'
import type { CountryOption } from '@/utils/countrySelect'
import type { IPhoneNumber } from '@/domain/interfaces/IPhoneNumber'

type Draft = { name: string; dialCode: string; number: string }

const emptyDraft = (): Draft => ({
    name: '',
    dialCode: DEFAULT_DIAL_CODE,
    number: '',
})

/**
 * Phone numbers are their own CRUD resource (GET/POST/PUT/DELETE
 * /account/phone-numbers) — confirmed against AccountController.cs
 * (Add/UpdatePhoneNumberCommand bind Name/DialCode/Number) — NOT a field on
 * the profile. Each add/edit/delete fires immediately instead of waiting on
 * the Profile form's Save button.
 */
const PhoneNumbersFields = () => {
    // Confirming by SMS needs the SMS service; while it is off the row shows the coming-soon badge and no request is made.
    const { isEnabled } = useMePolicy()
    const canConfirm = isEnabled('phoneVerification')
    const [phoneNumbers, setPhoneNumbers] = useState<IPhoneNumber[]>([])
    const [isLoading, setIsLoading] = useState(true)
    const [savingKey, setSavingKey] = useState<string | null>(null)
    const [draft, setDraft] = useState<Draft | null>(null)
    const [editingId, setEditingId] = useState<string | null>(null)
    const [editDraft, setEditDraft] = useState<Draft | null>(null)

    const load = useCallback(async () => {
        setIsLoading(true)
        try {
            const res = await apiGetPhoneNumbers()
            setPhoneNumbers(res.data ?? [])
        } catch (error) {
            showApiErrorToast(error, 'Unable to load phone numbers')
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

    const saveNew = async () => {
        if (!draft) return
        setSavingKey('new')
        try {
            await apiAddPhoneNumber(draft)
            // The add endpoint answers with the new id only, not the saved record: reload the list so the
            // new entry shows its name, dial code and number exactly as stored.
            await load()
            setDraft(null)
            toast.push(
                <Notification title="Phone number added" type="success" />,
                {
                    placement: 'top-center',
                },
            )
        } catch (error) {
            showApiErrorToast(error, 'Unable to add phone number')
        } finally {
            setSavingKey(null)
        }
    }

    const startEdit = (entry: IPhoneNumber) => {
        setEditingId(entry.id)
        setEditDraft({
            name: entry.name,
            dialCode: entry.dialCode,
            number: entry.number,
        })
    }

    const cancelEdit = () => {
        setEditingId(null)
        setEditDraft(null)
    }

    const saveEdit = async (id: string) => {
        if (!editDraft) return
        setSavingKey(id)
        try {
            await apiUpdatePhoneNumber(id, editDraft)
            // A changed number is unconfirmed again on the server; reload so the row shows the stored state.
            await load()
            cancelEdit()
        } catch (error) {
            showApiErrorToast(error, 'Unable to update phone number')
        } finally {
            setSavingKey(null)
        }
    }

    const deleteEntry = async (id: string) => {
        setSavingKey(id)
        try {
            await apiDeletePhoneNumber(id)
            setPhoneNumbers((prev) => prev.filter((p) => p.id !== id))
        } catch (error) {
            showApiErrorToast(error, 'Unable to delete phone number')
        } finally {
            setSavingKey(null)
        }
    }

    // Shared row editor for both the "add new" draft and an existing entry
    // being edited — same three fields (Name, Dial Code, Number) either way.
    const renderEditableRow = (
        value: Draft,
        onChange: (next: Draft) => void,
        onSave: () => void,
        onCancel: () => void,
        isBusy: boolean,
    ) => (
        <div className="border border-gray-200 dark:border-gray-700 rounded-lg p-3 flex flex-col md:flex-row items-start md:items-end gap-3">
            <Input
                value={value.name}
                className="md:max-w-[160px]"
                placeholder="e.g. Mobile, Work"
                onChange={(e) => onChange({ ...value, name: e.target.value })}
            />
            <div className="w-full md:w-56">
                <Select<CountryOption>
                    isSearchable
                    options={dialCodeOptions}
                    value={
                        dialCodeOptions.find(
                            (o) => o.value === value.dialCode,
                        ) ?? null
                    }
                    filterOption={filterCountryOption}
                    formatOptionLabel={formatCountryOptionLabel}
                    onChange={(opt) => {
                        if (opt) onChange({ ...value, dialCode: opt.value })
                    }}
                />
            </div>
            <Input
                value={value.number}
                className="flex-1"
                placeholder="555 0100"
                onChange={(e) => onChange({ ...value, number: e.target.value })}
            />
            <div className="flex items-center gap-1">
                <Button
                    type="button"
                    size="sm"
                    variant="solid"
                    loading={isBusy}
                    icon={<PiCheckDuotone />}
                    onClick={onSave}
                />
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
    )

    return (
        <AdaptiveCard>
            <div className="flex items-center justify-between mb-4">
                <div className="flex items-center gap-2">
                    <PiPhoneDuotone className="text-lg text-gray-500" />
                    <h5>Phone Numbers</h5>
                </div>
                <Tooltip
                    disabled={canAddAnother}
                    title="Save or cancel the phone number below before adding another"
                >
                    <Button
                        type="button"
                        size="sm"
                        variant="default"
                        disabled={!canAddAnother}
                        icon={<PiPlusDuotone />}
                        onClick={startAdd}
                    >
                        Add Phone Number
                    </Button>
                </Tooltip>
            </div>

            {!isLoading && phoneNumbers.length === 0 && !draft && (
                <p className="text-sm text-gray-400 text-center py-4">
                    No phone numbers yet. Click &quot;Add Phone Number&quot; to
                    add one.
                </p>
            )}

            <div className="flex flex-col gap-3">
                {phoneNumbers.map((entry) => {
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
                            className="border border-gray-200 dark:border-gray-700 rounded-lg p-3 flex items-center justify-between gap-3"
                        >
                            <div>
                                <p className="font-semibold text-sm">
                                    {entry.name || (
                                        <span className="text-gray-400 italic">
                                            —
                                        </span>
                                    )}
                                </p>
                                <p className="text-sm text-gray-500">
                                    {entry.dialCode} {entry.number}
                                </p>
                            </div>
                            <div className="flex items-center gap-2 ml-auto">
                                {entry.isVerified ? (
                                    <Tag className="text-xs bg-emerald-100 text-emerald-700">
                                        Confirmed
                                    </Tag>
                                ) : canConfirm ? (
                                    <PhoneConfirm
                                        phoneNumberId={entry.id}
                                        onConfirmed={load}
                                    />
                                ) : (
                                    <ComingSoonBadge feature="phoneConfirmation" />
                                )}
                            </div>
                            <div className="flex items-center gap-1">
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

export default PhoneNumbersFields
