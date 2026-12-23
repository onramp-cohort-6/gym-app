import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import Button from '@/kit/ui/Button'
import Checkbox from '@/kit/ui/Checkbox'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import { Form, FormItem } from '@/kit/ui/Form'
import { toInputDate } from '../hooks/time'
import type { SessionFormProps, SessionFormValues } from '../interfaces'

/** Error messages are locale keys, translated where they are shown. */
const schema = z
    .object({
        serviceId: z.string().min(1, 'gymSessions.errors.service'),
        coachUserId: z.string(),
        spaceId: z.string(),
        date: z.string().min(1, 'gymSessions.errors.date'),
        time: z.string().min(1, 'gymSessions.errors.time'),
        capacity: z
            .string()
            .regex(/^([1-9]\d*)?$/, 'gymSessions.errors.capacity'),
        repeatUntil: z.string(),
        notifyMembers: z.boolean(),
    })
    .refine((v) => !v.repeatUntil || v.repeatUntil > v.date, {
        path: ['repeatUntil'],
        message: 'gymSessions.errors.repeatUntil',
    })

const SessionForm = ({
    session,
    lookups,
    isSaving,
    onSubmit,
    onClose,
    onCancelSession,
}: SessionFormProps) => {
    const { t } = useTranslation()
    const {
        control,
        handleSubmit,
        formState: { errors },
    } = useForm<SessionFormValues>({
        resolver: zodResolver(schema),
        defaultValues: {
            serviceId: session?.serviceId ?? '',
            coachUserId: session?.coach?.userId ?? '',
            // The session carries the space's name only.
            spaceId:
                lookups.spaces.find((s) => s.name === session?.spaceName)?.id ??
                '',
            date: session ? toInputDate(session.localDate) : '',
            time: session?.localStartTime ?? '',
            capacity: session ? String(session.capacity) : '',
            repeatUntil: '',
            notifyMembers: true,
        },
    })

    const selects = [
        {
            name: 'serviceId' as const,
            label: t('gymSessions.service'),
            options: lookups.services
                .filter((s) => s.isActive || s.id === session?.serviceId)
                .map((s) => ({ value: s.id, label: s.name })),
        },
        {
            name: 'coachUserId' as const,
            label: t('gymSessions.coach'),
            options: [
                { value: '', label: t('gymSessions.noCoach') },
                ...lookups.coaches.map((c) => ({
                    value: c.userId,
                    label: c.displayName,
                })),
            ],
        },
        {
            name: 'spaceId' as const,
            label: t('gymSessions.space'),
            options: [
                { value: '', label: t('gymSessions.noSpace') },
                ...lookups.spaces.map((s) => ({ value: s.id, label: s.name })),
            ],
        },
    ]

    const inputs = [
        { name: 'date' as const, type: 'date', label: t('gymSessions.date') },
        { name: 'time' as const, type: 'time', label: t('gymSessions.time') },
        {
            name: 'capacity' as const,
            type: 'text',
            label: t('gymSessions.capacity'),
        },
        // A series is only made when creating; moving changes this one session.
        ...(session
            ? []
            : [
                  {
                      name: 'repeatUntil' as const,
                      type: 'date',
                      label: t('gymSessions.repeatUntil'),
                  },
              ]),
    ]

    const errorText = (key?: string) => (key ? t(key) : undefined)

    return (
        <Form onSubmit={handleSubmit((values) => void onSubmit(values))}>
            {selects.map(({ name, label, options }) => (
                <FormItem
                    key={name}
                    label={label}
                    invalid={Boolean(errors[name])}
                    errorMessage={errorText(errors[name]?.message)}
                >
                    <Controller
                        name={name}
                        control={control}
                        render={({ field }) => (
                            <Select
                                // A session keeps its service; only when and where it runs can change.
                                isDisabled={name === 'serviceId' && !!session}
                                options={options}
                                value={
                                    options.find(
                                        (o) => o.value === field.value,
                                    ) ?? null
                                }
                                onChange={(o) => field.onChange(o?.value ?? '')}
                            />
                        )}
                    />
                </FormItem>
            ))}
            {inputs.map(({ name, type, label }) => (
                <FormItem
                    key={name}
                    label={label}
                    invalid={Boolean(errors[name])}
                    errorMessage={errorText(errors[name]?.message)}
                >
                    <Controller
                        name={name}
                        control={control}
                        render={({ field }) => (
                            <Input
                                type={type}
                                placeholder={
                                    name === 'capacity'
                                        ? t('gymSessions.capacityHint')
                                        : undefined
                                }
                                {...field}
                            />
                        )}
                    />
                </FormItem>
            ))}
            {session && (
                <Controller
                    name="notifyMembers"
                    control={control}
                    render={({ field }) => (
                        <Checkbox
                            checked={field.value}
                            onChange={(checked) => field.onChange(checked)}
                        >
                            {t('gymSessions.notify')}
                        </Checkbox>
                    )}
                />
            )}
            <div className="flex flex-wrap justify-end gap-2 mt-6">
                {session && (
                    <Button
                        type="button"
                        className="ltr:mr-auto rtl:ml-auto"
                        disabled={isSaving}
                        onClick={onCancelSession}
                    >
                        {t('gymSessions.cancelSession')}
                    </Button>
                )}
                <Button type="button" disabled={isSaving} onClick={onClose}>
                    {t('gymSessions.close')}
                </Button>
                <Button type="submit" variant="solid" loading={isSaving}>
                    {t('gymSessions.save')}
                </Button>
            </div>
        </Form>
    )
}

export default SessionForm
