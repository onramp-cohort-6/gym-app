import { useState } from 'react'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import { FormItem } from '@/kit/ui/Form'
import { PiArrowsClockwiseDuotone, PiTrashDuotone } from 'react-icons/pi'
import { useResendTemplates } from './hooks/useResendTemplates'
import type { SavedEmailTemplate } from '@/domain/interfaces/IAccountSettings'

export interface EmailTemplatesEditorProps {
    integrationId: string
    /** Templates can only be listed from Resend once a key is saved. */
    hasSecret: boolean
    templates: SavedEmailTemplate[]
    onChange: (templates: SavedEmailTemplate[]) => void
}

interface TemplateOption {
    value: string
    label: string
}

/**
 * Lets an admin choose which Resend templates the app can send with the saved key: pick from the
 * templates published in the Resend account, or add one by alias. The list is kept in the
 * integration's `templatesJson` setting and is saved with the main Save button.
 */
const EmailTemplatesEditor = ({
    integrationId,
    hasSecret,
    templates,
    onChange,
}: EmailTemplatesEditorProps) => {
    const published = useResendTemplates(integrationId, hasSecret)
    const [pickedAlias, setPickedAlias] = useState<string | null>(null)
    const [alias, setAlias] = useState('')
    const [label, setLabel] = useState('')
    const [subject, setSubject] = useState('')

    const options: TemplateOption[] = published.templates
        .map((t) => ({
            value: t.alias || t.id,
            label: t.alias ? `${t.name} (${t.alias})` : t.name,
        }))
        .filter((o) => !templates.some((s) => s.alias === o.value))

    const addTemplate = (template: SavedEmailTemplate) => {
        if (
            !template.alias ||
            templates.some((t) => t.alias === template.alias)
        )
            return
        onChange([...templates, template])
    }

    const addPicked = () => {
        const match = published.templates.find(
            (t) => (t.alias || t.id) === pickedAlias,
        )
        if (!match || !pickedAlias) return
        addTemplate({ alias: pickedAlias, label: match.name, subject: '' })
        setPickedAlias(null)
    }

    const addManual = () => {
        const trimmed = alias.trim()
        if (!trimmed) return
        addTemplate({
            alias: trimmed,
            label: label.trim() || trimmed,
            subject: subject.trim(),
        })
        setAlias('')
        setLabel('')
        setSubject('')
    }

    return (
        <div className="mt-2 pt-4 border-t border-gray-200 dark:border-gray-600">
            <p className="text-sm font-semibold">Templates</p>
            <p className="text-xs text-gray-400 mb-3">
                Templates you can send with this API key. Add a template that is
                published in your Resend account, then save. They show up in the
                test panel below.
            </p>

            {hasSecret ? (
                <div className="mb-3">
                    <div className="flex items-end gap-2">
                        <div className="flex-1">
                            <FormItem
                                label="Published in Resend"
                                className="mb-0"
                            >
                                <Select<TemplateOption>
                                    isClearable
                                    isLoading={published.loading}
                                    options={options}
                                    placeholder={
                                        published.unavailableReason
                                            ? 'List not available'
                                            : 'Choose a published template'
                                    }
                                    value={
                                        options.find(
                                            (o) => o.value === pickedAlias,
                                        ) ?? null
                                    }
                                    onChange={(opt) =>
                                        setPickedAlias(opt ? opt.value : null)
                                    }
                                />
                            </FormItem>
                        </div>
                        <Button
                            type="button"
                            variant="default"
                            disabled={!pickedAlias}
                            onClick={addPicked}
                        >
                            Add
                        </Button>
                        <Button
                            type="button"
                            variant="plain"
                            title="Reload the list from Resend"
                            icon={<PiArrowsClockwiseDuotone />}
                            loading={published.loading}
                            onClick={() => void published.reload()}
                        >
                            Reload
                        </Button>
                    </div>
                    {published.unavailableReason && (
                        <p className="text-xs text-amber-500 mt-1">
                            {published.unavailableReason}
                        </p>
                    )}
                </div>
            ) : (
                <p className="text-xs text-gray-400 mb-3">
                    Save an API key first to load the templates published in
                    Resend, or add one by alias below.
                </p>
            )}

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-2 items-end">
                <FormItem label="Alias" className="mb-0">
                    <Input
                        placeholder="welcome-email"
                        value={alias}
                        onChange={(e) => setAlias(e.target.value)}
                    />
                </FormItem>
                <FormItem label="Name" className="mb-0">
                    <Input
                        placeholder="Welcome email"
                        value={label}
                        onChange={(e) => setLabel(e.target.value)}
                    />
                </FormItem>
                <FormItem label="Default subject" className="mb-0">
                    <Input
                        placeholder="Welcome to App"
                        value={subject}
                        onChange={(e) => setSubject(e.target.value)}
                    />
                </FormItem>
            </div>
            <Button
                type="button"
                variant="default"
                size="sm"
                className="mt-2"
                disabled={!alias.trim()}
                onClick={addManual}
            >
                Add by alias
            </Button>

            <div className="mt-4 flex flex-col gap-2">
                {templates.length === 0 && (
                    <p className="text-xs text-gray-400">
                        No templates added yet.
                    </p>
                )}
                {templates.map((template) => (
                    <div
                        key={template.alias}
                        className="flex items-center justify-between gap-3 rounded-lg border border-gray-200 dark:border-gray-600 px-3 py-2"
                    >
                        <div className="min-w-0">
                            <p className="text-sm font-medium truncate">
                                {template.label}
                            </p>
                            <p className="text-xs text-gray-400 truncate">
                                {template.alias}
                                {template.subject
                                    ? ` · ${template.subject}`
                                    : ''}
                            </p>
                        </div>
                        <Button
                            type="button"
                            size="xs"
                            variant="plain"
                            icon={<PiTrashDuotone />}
                            onClick={() =>
                                onChange(
                                    templates.filter(
                                        (t) => t.alias !== template.alias,
                                    ),
                                )
                            }
                        >
                            Remove
                        </Button>
                    </div>
                ))}
            </div>
        </div>
    )
}

export default EmailTemplatesEditor
