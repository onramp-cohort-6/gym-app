import { useMemo, useState } from 'react'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import { FormItem } from '@/kit/ui/Form'
import { PiPlusDuotone, PiTrashDuotone } from 'react-icons/pi'
import { useSendTestEmail } from './hooks/useSendTestEmail'
import {
    CODE_TEMPLATE_CHOICE,
    PLAIN_TEST_CHOICE,
    SAVED_TEMPLATE_PREFIX,
} from './integrationSettings'
import type {
    SavedEmailTemplate,
    SendTestEmailPayload,
} from '@/domain/interfaces/IAccountSettings'

export interface TestEmailPanelProps {
    integrationId: string
    /** Templates currently listed in the Templates section (saved or not yet saved: the alias is all the backend needs). */
    templates: SavedEmailTemplate[]
    /** The integration is on AND the policy says test email is available. */
    canSend: boolean
    isEnabled: boolean
    onTurnOn: () => Promise<void>
}

interface ChoiceOption {
    value: string
    label: string
}

interface VariableRow {
    id: number
    key: string
    value: string
}

const DEFAULT_PLAIN_SUBJECT = 'Test email from React Admin Starter'
const DEFAULT_PLAIN_BODY =
    'This is a test email — if you received it, Resend is configured correctly.'

/**
 * "Send a test email" for the Resend integration: a plain message, the shared one-time-code
 * template, or any saved template (with its variables and an optional subject).
 */
const TestEmailPanel = ({
    integrationId,
    templates,
    canSend,
    isEnabled,
    onTurnOn,
}: TestEmailPanelProps) => {
    const { sending, send } = useSendTestEmail(integrationId)
    const [choice, setChoice] = useState<string>(PLAIN_TEST_CHOICE)
    const [to, setTo] = useState('')
    const [subject, setSubject] = useState(DEFAULT_PLAIN_SUBJECT)
    const [body, setBody] = useState(DEFAULT_PLAIN_BODY)
    const [rows, setRows] = useState<VariableRow[]>([])
    const [turningOn, setTurningOn] = useState(false)

    const options: ChoiceOption[] = useMemo(
        () => [
            { value: PLAIN_TEST_CHOICE, label: 'Plain test message' },
            {
                value: CODE_TEMPLATE_CHOICE,
                label: 'Verification code template (code-email)',
            },
            ...templates.map((t) => ({
                value: `${SAVED_TEMPLATE_PREFIX}${t.alias}`,
                label: `${t.label} (${t.alias})`,
            })),
        ],
        [templates],
    )

    const selectedTemplate = choice.startsWith(SAVED_TEMPLATE_PREFIX)
        ? (templates.find(
              (t) => t.alias === choice.slice(SAVED_TEMPLATE_PREFIX.length),
          ) ?? null)
        : null

    const handleChoice = (value: string) => {
        setChoice(value)
        setRows([])
        if (value === PLAIN_TEST_CHOICE) setSubject(DEFAULT_PLAIN_SUBJECT)
        else if (value.startsWith(SAVED_TEMPLATE_PREFIX)) {
            const t = templates.find(
                (x) => x.alias === value.slice(SAVED_TEMPLATE_PREFIX.length),
            )
            setSubject(t?.subject ?? '')
        } else setSubject('')
    }

    const buildPayload = (): SendTestEmailPayload => {
        if (choice === CODE_TEMPLATE_CHOICE)
            return { to: to.trim(), useCodeTemplate: true }
        if (selectedTemplate) {
            const variables: Record<string, string> = {}
            for (const row of rows) {
                if (row.key.trim()) variables[row.key.trim()] = row.value
            }
            return {
                to: to.trim(),
                templateAlias: selectedTemplate.alias,
                ...(subject.trim() ? { subject: subject.trim() } : {}),
                ...(Object.keys(variables).length > 0 ? { variables } : {}),
            }
        }
        return { to: to.trim(), subject, body }
    }

    const updateRow = (id: number, patch: Partial<VariableRow>) =>
        setRows((prev) =>
            prev.map((r) => (r.id === id ? { ...r, ...patch } : r)),
        )

    const handleTurnOn = async () => {
        setTurningOn(true)
        try {
            await onTurnOn()
        } finally {
            setTurningOn(false)
        }
    }

    return (
        <div className="mt-4 pt-4 border-t border-gray-200 dark:border-gray-600 max-w-lg">
            <p className="text-sm font-semibold mb-1">Send a test email</p>
            <p className="text-xs text-gray-400 mb-3">
                Sends a real email with the saved key, so use your own address.
            </p>

            {!canSend && (
                <div className="mb-3 rounded-lg border border-amber-300 px-3 py-2 text-sm">
                    {isEnabled ? (
                        <p>
                            The email service is not active yet. Check that the
                            key is entered (re-enter it if the page says it
                            cannot be read), the Default From address is set,
                            this integration is on, and the server has the Email
                            provider set to Resend. Then save again.
                        </p>
                    ) : (
                        <div className="flex items-center justify-between gap-3">
                            <p>
                                Turn this integration on to send a test email.
                            </p>
                            <Button
                                type="button"
                                size="xs"
                                variant="solid"
                                loading={turningOn}
                                onClick={() => void handleTurnOn()}
                            >
                                Turn on
                            </Button>
                        </div>
                    )}
                </div>
            )}

            <div className="flex flex-col gap-3">
                <FormItem label="What to send">
                    <Select<ChoiceOption>
                        options={options}
                        value={
                            options.find((o) => o.value === choice) ??
                            options[0]
                        }
                        onChange={(opt) =>
                            handleChoice(opt ? opt.value : PLAIN_TEST_CHOICE)
                        }
                    />
                </FormItem>
                <FormItem label="To">
                    <Input
                        placeholder="you@example.com"
                        value={to}
                        onChange={(e) => setTo(e.target.value)}
                    />
                </FormItem>

                {choice !== CODE_TEMPLATE_CHOICE && (
                    <FormItem
                        label={
                            selectedTemplate ? 'Subject (optional)' : 'Subject'
                        }
                    >
                        <Input
                            value={subject}
                            onChange={(e) => setSubject(e.target.value)}
                        />
                    </FormItem>
                )}

                {choice === PLAIN_TEST_CHOICE && (
                    <FormItem label="Body">
                        <Input
                            textArea
                            rows={3}
                            value={body}
                            onChange={(e) => setBody(e.target.value)}
                        />
                    </FormItem>
                )}

                {choice === CODE_TEMPLATE_CHOICE && (
                    <p className="text-xs text-gray-400">
                        Sends the shared one-time-code template with a sample
                        code (123456).
                    </p>
                )}

                {selectedTemplate && (
                    <div>
                        <p className="text-sm font-medium mb-2">Variables</p>
                        <div className="flex flex-col gap-2">
                            {rows.map((row) => (
                                <div
                                    key={row.id}
                                    className="flex items-center gap-2"
                                >
                                    <Input
                                        placeholder="NAME"
                                        value={row.key}
                                        onChange={(e) =>
                                            updateRow(row.id, {
                                                key: e.target.value,
                                            })
                                        }
                                    />
                                    <Input
                                        placeholder="value"
                                        value={row.value}
                                        onChange={(e) =>
                                            updateRow(row.id, {
                                                value: e.target.value,
                                            })
                                        }
                                    />
                                    <Button
                                        type="button"
                                        size="xs"
                                        variant="plain"
                                        icon={<PiTrashDuotone />}
                                        onClick={() =>
                                            setRows((prev) =>
                                                prev.filter(
                                                    (r) => r.id !== row.id,
                                                ),
                                            )
                                        }
                                    />
                                </div>
                            ))}
                        </div>
                        <Button
                            type="button"
                            size="xs"
                            variant="plain"
                            className="mt-2"
                            icon={<PiPlusDuotone />}
                            onClick={() =>
                                setRows((prev) => [
                                    ...prev,
                                    {
                                        id: (prev.at(-1)?.id ?? 0) + 1,
                                        key: '',
                                        value: '',
                                    },
                                ])
                            }
                        >
                            Add variable
                        </Button>
                    </div>
                )}

                <Button
                    type="button"
                    variant="default"
                    className="self-start"
                    loading={sending}
                    disabled={!to.trim() || !canSend}
                    onClick={() => void send(buildPayload())}
                >
                    Send test email
                </Button>
            </div>
        </div>
    )
}

export default TestEmailPanel
