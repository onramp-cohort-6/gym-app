import { useMemo } from 'react'
import { workspaceLabel } from '@/utils/workspaceLabel'
import { useTranslation } from 'react-i18next'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { ComingSoonBadge } from '@/components/ComingSoon'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import Checkbox from '@/kit/ui/Checkbox'
import DatePicker from '@/kit/ui/DatePicker'
import type {
    NotificationType,
    SendNotificationInput,
    TargetScope,
} from '@/domain/interfaces/INotification'
import type { ComposeFormProps } from '../../interfaces'

type Option = { value: string; label: string }

type ScopeOption = { value: TargetScope; label: string }

type TypeOption = { value: NotificationType; label: string }

const schema = z
    .object({
        title: z.string().min(1, 'Title is required'),
        body: z.string().min(1, 'Body is required'),
        type: z.enum(['Info', 'Success', 'Warning', 'Error', 'Announcement']),
        link: z.string().optional(),
        scope: z.enum(['All', 'ByWorkspace', 'ByUser']),
        workspaceIds: z.array(z.string()),
        userIds: z.array(z.string()),
        expiresAt: z.date().nullable().optional(),
        sendWhatsApp: z.boolean(),
    })
    .superRefine((val, ctx) => {
        if (val.scope === 'ByWorkspace' && val.workspaceIds.length === 0) {
            ctx.addIssue({
                code: z.ZodIssueCode.custom,
                path: ['workspaceIds'],
                message: 'Select at least one workspace',
            })
        }
        if (val.scope === 'ByUser' && val.userIds.length === 0) {
            ctx.addIssue({
                code: z.ZodIssueCode.custom,
                path: ['userIds'],
                message: 'Select at least one user',
            })
        }
    })

type FormValues = z.infer<typeof schema>

const ComposeForm = ({
    isSubmitting,
    workspaces,
    users,
    isGymScoped,
    gymWorkspaceId,
    deliveryChannels,
    onSubmit,
}: ComposeFormProps) => {
    const { t } = useTranslation()
    // WhatsApp is delivered by the backend outbox; Email and SMS are still stored only.
    const hasUndeliveredChannel = deliveryChannels.email || deliveryChannels.sms
    const workspaceOptions = useMemo<Option[]>(
        () =>
            workspaces.map((w) => ({ value: w.id, label: workspaceLabel(w) })),
        [workspaces],
    )

    const userOptions = useMemo<Option[]>(
        () =>
            users.map((u) => ({
                value: u.id,
                label: u.email,
            })),
        [users],
    )

    // Gym staff can only reach their own gym: no "All", no workspace picker.
    const scopeOptions: ScopeOption[] = isGymScoped
        ? [{ value: 'ByWorkspace', label: 'Everyone in my gym' }]
        : [
              { value: 'All', label: 'All' },
              { value: 'ByWorkspace', label: 'By Workspace' },
              { value: 'ByUser', label: 'By User' },
          ]

    const typeOptions: TypeOption[] = [
        { value: 'Info', label: 'Info' },
        { value: 'Success', label: 'Success' },
        { value: 'Warning', label: 'Warning' },
        { value: 'Error', label: 'Error' },
        { value: 'Announcement', label: 'Announcement' },
    ]

    const {
        register,
        handleSubmit,
        watch,
        setValue,
        formState: { errors },
    } = useForm<FormValues>({
        resolver: zodResolver(schema),
        defaultValues: {
            type: 'Info',
            scope: isGymScoped ? 'ByWorkspace' : 'All',
            workspaceIds: isGymScoped && gymWorkspaceId ? [gymWorkspaceId] : [],
            userIds: [],
            expiresAt: null,
            sendWhatsApp: false,
        },
    })

    const scope = watch('scope')

    const submit = (values: FormValues) => {
        // Channel flags: Internal 1, Email 2, SMS 4, WhatsApp 8.
        const channels =
            1 + (deliveryChannels.whatsApp && values.sendWhatsApp ? 8 : 0)
        const input: SendNotificationInput = {
            title: values.title,
            body: values.body,
            type: values.type,
            link: values.link || undefined,
            channels,
            targeting: {
                scope: values.scope,
                workspaceIds:
                    values.scope !== 'ByWorkspace'
                        ? []
                        : isGymScoped
                          ? gymWorkspaceId
                              ? [gymWorkspaceId]
                              : []
                          : values.workspaceIds,
                userIds: values.scope === 'ByUser' ? values.userIds : [],
            },
            expiresAt: values.expiresAt ? values.expiresAt.toISOString() : null,
        }

        onSubmit(input)
    }

    return (
        <form className="space-y-4" onSubmit={handleSubmit(submit)}>
            <div>
                <div className="text-sm font-medium mb-1">Title</div>
                <Input {...register('title')} placeholder="Title" />
                {errors.title?.message && (
                    <div className="text-sm text-red-600 mt-1">
                        {errors.title.message}
                    </div>
                )}
            </div>

            <div>
                <div className="text-sm font-medium mb-1">Body</div>
                <Input
                    asElement="textarea"
                    rows={5}
                    {...register('body')}
                    placeholder="Write your notification..."
                />
                {errors.body?.message && (
                    <div className="text-sm text-red-600 mt-1">
                        {errors.body.message}
                    </div>
                )}
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                    <div className="text-sm font-medium mb-1">Type</div>
                    <Select<TypeOption, false>
                        options={typeOptions}
                        value={typeOptions.find(
                            (o) => o.value === watch('type'),
                        )}
                        onChange={(opt) =>
                            setValue('type', opt?.value ?? 'Info')
                        }
                    />
                </div>

                <div>
                    <div className="text-sm font-medium mb-1">Link</div>
                    <Input
                        {...register('link')}
                        placeholder="/path or https://..."
                    />
                </div>
            </div>

            <div>
                <div className="text-sm font-medium mb-1">Targeting</div>
                <Select<ScopeOption, false>
                    options={scopeOptions}
                    value={scopeOptions.find((o) => o.value === scope)}
                    onChange={(opt) => setValue('scope', opt?.value ?? 'All')}
                />
                {isGymScoped && (
                    <div className="mt-2 flex items-center gap-2 text-sm text-gray-500">
                        Pick members
                        <ComingSoonBadge feature="gymMemberPicker" />
                    </div>
                )}

                {scope === 'ByWorkspace' && !isGymScoped && (
                    <div className="mt-3">
                        <div className="text-sm font-medium mb-1">
                            Workspaces
                        </div>
                        <Select<Option, true>
                            isMulti
                            options={workspaceOptions}
                            value={workspaceOptions.filter((o) =>
                                watch('workspaceIds').includes(o.value),
                            )}
                            onChange={(opts) =>
                                setValue(
                                    'workspaceIds',
                                    (opts ?? []).map((o) => o.value),
                                )
                            }
                        />
                        {errors.workspaceIds?.message && (
                            <div className="text-sm text-red-600 mt-1">
                                {errors.workspaceIds.message}
                            </div>
                        )}
                    </div>
                )}

                {scope === 'ByUser' && !isGymScoped && (
                    <div className="mt-3">
                        <div className="text-sm font-medium mb-1">Users</div>
                        <Select<Option, true>
                            isMulti
                            options={userOptions}
                            value={userOptions.filter((o) =>
                                watch('userIds').includes(o.value),
                            )}
                            onChange={(opts) =>
                                setValue(
                                    'userIds',
                                    (opts ?? []).map((o) => o.value),
                                )
                            }
                        />
                        {errors.userIds?.message && (
                            <div className="text-sm text-red-600 mt-1">
                                {errors.userIds.message}
                            </div>
                        )}
                    </div>
                )}
            </div>

            <div>
                <div className="text-sm font-medium mb-2">Channels</div>
                <div className="flex flex-col gap-2">
                    <Checkbox checked readOnly>
                        Internal
                    </Checkbox>

                    {deliveryChannels.email && (
                        <Checkbox disabled>Email</Checkbox>
                    )}
                    {deliveryChannels.sms && <Checkbox disabled>SMS</Checkbox>}
                    {deliveryChannels.whatsApp && (
                        <>
                            <Checkbox
                                checked={watch('sendWhatsApp')}
                                onChange={(checked) =>
                                    setValue('sendWhatsApp', checked)
                                }
                            >
                                WhatsApp
                            </Checkbox>
                            <p className="text-xs text-gray-500">
                                {t('policy.compose.whatsAppNote')}
                            </p>
                        </>
                    )}
                    {hasUndeliveredChannel && (
                        <p className="text-xs text-gray-500">
                            {t('policy.compose.deliveryNote')}
                        </p>
                    )}
                </div>
            </div>

            <div>
                <div className="text-sm font-medium mb-1">Expires At</div>
                <DatePicker
                    clearable
                    value={watch('expiresAt') ?? null}
                    type="dateTime"
                    onChange={(d) => setValue('expiresAt', d)}
                />
            </div>

            <div className="pt-2">
                <Button variant="solid" type="submit" loading={isSubmitting}>
                    Send Now
                </Button>
            </div>
        </form>
    )
}

export default ComposeForm
