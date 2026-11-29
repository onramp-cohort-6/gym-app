import { useEffect, useState } from 'react'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Tag from '@/kit/ui/Tag'
import PasswordInput from '@/kit/shared/PasswordInput'
import { FormItem, Form } from '@/kit/ui/Form'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import { PiArrowLeftDuotone } from 'react-icons/pi'
import EmailTemplatesEditor from './EmailTemplatesEditor'
import IntegrationLimitsFields from './IntegrationLimitsFields'
import IntegrationStatusCard from './IntegrationStatusCard'
import TestEmailPanel from './TestEmailPanel'
import {
    TEMPLATES_KEY,
    digitsOnly,
    isLimitKey,
    parseTemplates,
    serializeTemplates,
} from './integrationSettings'
import type {
    Integration,
    IntegrationSettingsField,
    SavedEmailTemplate,
} from '@/domain/interfaces/IAccountSettings'

export interface IntegrationDetailProps {
    integration: Integration
    /** The policy's `sendTestEmail` capability — the test-email panel is disabled unless it's on. */
    canSendTestEmail: boolean
    onBack: () => void
    onToggle: (id: string, isEnabled: boolean) => Promise<void>
    onSave: (
        id: string,
        settings: Record<string, string>,
        secret?: string,
    ) => Promise<void>
}

const parseSchema = (raw: string | null): IntegrationSettingsField[] => {
    if (!raw) return []
    try {
        return JSON.parse(raw) as IntegrationSettingsField[]
    } catch {
        return []
    }
}

const parseSettings = (raw: string | null): Record<string, string> => {
    if (!raw) return {}
    try {
        return JSON.parse(raw) as Record<string, string>
    } catch {
        return {}
    }
}

/**
 * A full section for one integration's settings, driven by `integration.settingsSchemaJson`.
 * Rate limits get their own "Limits" block, and the Resend integration adds a Templates block and a
 * test panel that stays right under the form after saving. A field typed `secret` is never
 * prefilled: only the masked preview (first 5 characters) is shown, and leaving the box empty keeps
 * the saved key.
 */
const IntegrationDetail = ({
    integration,
    canSendTestEmail,
    onBack,
    onToggle,
    onSave,
}: IntegrationDetailProps) => {
    const [values, setValues] = useState<Record<string, string>>({})
    const [templates, setTemplates] = useState<SavedEmailTemplate[]>([])
    const [submitting, setSubmitting] = useState(false)

    const fields = parseSchema(integration.settingsSchemaJson)
    const secretField = fields.find((f) => f.type === 'secret')
    const textFields = fields.filter((f) => f.type === 'text')
    const limitFields = textFields.filter((f) => isLimitKey(f.key))
    const plainFields = textFields.filter(
        (f) => f.key !== TEMPLATES_KEY && !isLimitKey(f.key),
    )
    const supportsTemplates = textFields.some((f) => f.key === TEMPLATES_KEY)
    const hasSecret = integration.hasSecret ?? integration.secretMasked != null

    useEffect(() => {
        const saved = parseSettings(integration.settingsJson)
        const initial: Record<string, string> = {}
        for (const field of parseSchema(integration.settingsSchemaJson)) {
            if (field.type === 'text')
                initial[field.key] = saved[field.key] ?? ''
        }
        setValues(initial)
        setTemplates(parseTemplates(saved[TEMPLATES_KEY]))
        // Reset only when a different integration is opened — a save keeps what was typed.
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [integration.id])

    const setValue = (key: string, value: string) =>
        setValues((prev) => ({ ...prev, [key]: value }))

    const handleSubmit = async () => {
        setSubmitting(true)
        try {
            const settings: Record<string, string> = {}
            for (const field of textFields) {
                settings[field.key] =
                    field.key === TEMPLATES_KEY
                        ? serializeTemplates(templates)
                        : isLimitKey(field.key)
                          ? digitsOnly(values[field.key] ?? '')
                          : (values[field.key] ?? '')
            }
            const secretValue = secretField
                ? values[secretField.key]
                : undefined
            await onSave(integration.id, settings, secretValue || undefined)
            // The new key is saved: never keep it in the box.
            if (secretField) setValue(secretField.key, '')
        } catch (error) {
            showErrorToast(error, 'Unable to save integration settings')
        } finally {
            setSubmitting(false)
        }
    }

    const showTestPanel = integration.code === 'resend-email' && hasSecret
    const hasRightColumn =
        integration.code === 'resend-email' &&
        (supportsTemplates || showTestPanel)

    return (
        <div className="flex flex-col gap-4">
            <Button
                type="button"
                variant="plain"
                size="sm"
                icon={<PiArrowLeftDuotone />}
                className="self-start"
                onClick={onBack}
            >
                Back to Integrations
            </Button>

            <div>
                <h4 className="mb-1">{integration.name}</h4>
                <p className="text-sm text-gray-500">
                    {integration.description}
                </p>
            </div>

            <div
                className={
                    hasRightColumn
                        ? 'grid items-start gap-x-12 gap-y-8 xl:grid-cols-2'
                        : ''
                }
            >
                <Form
                    onSubmit={(e) => {
                        e.preventDefault()
                        void handleSubmit()
                    }}
                >
                    <div className="flex max-w-xl flex-col gap-4">
                        {fields.length === 0 && (
                            <p className="text-sm text-gray-400">
                                This integration has no configurable settings.
                            </p>
                        )}

                        {secretField && (
                            <FormItem label={secretField.label}>
                                {integration.secretUnreadable && (
                                    <div className="mb-2 rounded-lg border border-red-300 px-3 py-2 text-sm text-red-600">
                                        The saved key cannot be read by this
                                        server (it was saved while the app ran
                                        from another folder or with another key
                                        ring). Enter the key again and save:
                                        until then this service is off.
                                    </div>
                                )}
                                <div className="mb-2 flex items-center gap-2">
                                    {hasSecret ? (
                                        <>
                                            <Tag className="bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-300">
                                                Key is set
                                            </Tag>
                                            {integration.secretMasked && (
                                                <span className="font-mono text-sm text-gray-500">
                                                    {integration.secretMasked}
                                                </span>
                                            )}
                                        </>
                                    ) : (
                                        <Tag>Not set</Tag>
                                    )}
                                </div>
                                <PasswordInput
                                    autoComplete="new-password"
                                    placeholder={
                                        hasSecret
                                            ? 'Enter a new key to replace it'
                                            : 'Paste the key here'
                                    }
                                    value={values[secretField.key] ?? ''}
                                    onChange={(e) =>
                                        setValue(
                                            secretField.key,
                                            e.target.value,
                                        )
                                    }
                                />
                                <p className="text-xs text-gray-400 mt-1">
                                    {hasSecret
                                        ? 'The saved key is never shown. Leave this empty to keep it.'
                                        : 'The key is stored encrypted and is never shown again.'}
                                </p>
                            </FormItem>
                        )}

                        {plainFields.map((field) => (
                            <FormItem key={field.key} label={field.label}>
                                <Input
                                    value={values[field.key] ?? ''}
                                    onChange={(e) =>
                                        setValue(field.key, e.target.value)
                                    }
                                />
                            </FormItem>
                        ))}

                        <IntegrationLimitsFields
                            fields={limitFields}
                            values={values}
                            onChange={setValue}
                        />

                        {fields.length > 0 && (
                            <div className="flex justify-end gap-2 mt-2">
                                <Button
                                    variant="solid"
                                    type="submit"
                                    loading={submitting}
                                >
                                    Save
                                </Button>
                            </div>
                        )}
                    </div>
                </Form>

                {hasRightColumn && (
                    <div className="flex flex-col gap-6 xl:sticky xl:top-4">
                        <IntegrationStatusCard
                            hasSecret={hasSecret}
                            secretUnreadable={
                                integration.secretUnreadable === true
                            }
                            isEnabled={integration.isEnabled}
                            serviceActive={canSendTestEmail}
                            from={values['defaultFrom'] ?? ''}
                            isEmail={integration.code === 'resend-email'}
                        />
                        {supportsTemplates &&
                            integration.code === 'resend-email' && (
                                <EmailTemplatesEditor
                                    integrationId={integration.id}
                                    hasSecret={hasSecret}
                                    templates={templates}
                                    onChange={setTemplates}
                                />
                            )}

                        {showTestPanel && (
                            <TestEmailPanel
                                integrationId={integration.id}
                                templates={templates}
                                isEnabled={integration.isEnabled}
                                canSend={
                                    integration.isEnabled && canSendTestEmail
                                }
                                onTurnOn={() => onToggle(integration.id, true)}
                            />
                        )}
                    </div>
                )}
            </div>
        </div>
    )
}

export default IntegrationDetail
