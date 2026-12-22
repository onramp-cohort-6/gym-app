import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import AsyncSelect from 'react-select/async'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import { Form, FormItem } from '@/kit/ui/Form'
import { apiLookupGymMembers } from '@/infrastructure/api/gym/gymAdminApi'
import type { CorrectionFormProps, CorrectionValues } from '../interfaces'

interface MemberOption {
    value: string
    label: string
}

const loadMembers = async (search: string): Promise<MemberOption[]> => {
    // The lookup needs two characters; a failure just shows no options (the form still validates the member).
    if (search.trim().length < 2) return []
    try {
        const members = await apiLookupGymMembers(search.trim())
        return members.map((member) => ({
            value: member.userId,
            label: member.memberNumber
                ? `${member.displayName} (${member.memberNumber})`
                : member.displayName,
        }))
    } catch {
        return []
    }
}

/** The reason is required and capped at 200 characters by the API. */
const CorrectionForm = ({
    isSubmitting,
    onSubmit,
    onCancel,
    today,
}: CorrectionFormProps) => {
    const { t } = useTranslation()

    const schema = z.object({
        userId: z.string().min(1, t('gym.checkInLog.memberRequired')),
        date: z
            .string()
            .min(1, t('gym.checkInLog.dateRequired'))
            .refine(
                (value) => value <= today,
                t('gym.checkInLog.dateInFuture'),
            ),
        reason: z
            .string()
            .trim()
            .min(1, t('gym.checkInLog.reasonRequired'))
            .max(200, t('gym.checkInLog.reasonTooLong')),
    })

    const {
        control,
        handleSubmit,
        formState: { errors },
    } = useForm<CorrectionValues>({
        resolver: zodResolver(schema),
        defaultValues: { userId: '', date: today, reason: '' },
    })

    return (
        <Form onSubmit={handleSubmit((values) => void onSubmit(values))}>
            <p className="mb-4 text-sm text-gray-500">
                {t('gym.checkInLog.correctionHint')}
            </p>
            <FormItem
                label={t('gym.checkInLog.member')}
                invalid={Boolean(errors.userId)}
                errorMessage={errors.userId?.message}
            >
                <Controller
                    name="userId"
                    control={control}
                    render={({ field }) => (
                        <Select<MemberOption>
                            cacheOptions
                            componentAs={AsyncSelect}
                            loadOptions={loadMembers}
                            placeholder={t('gym.checkInLog.searchMember')}
                            noOptionsMessage={() =>
                                t('gym.checkInLog.typeToSearch')
                            }
                            onChange={(option) =>
                                field.onChange(option?.value ?? '')
                            }
                        />
                    )}
                />
            </FormItem>
            <FormItem
                label={t('gym.checkInLog.day')}
                invalid={Boolean(errors.date)}
                errorMessage={errors.date?.message}
            >
                <Controller
                    name="date"
                    control={control}
                    render={({ field }) => (
                        <Input type="date" max={today} {...field} />
                    )}
                />
            </FormItem>
            <FormItem
                label={t('gym.checkInLog.reason')}
                invalid={Boolean(errors.reason)}
                errorMessage={errors.reason?.message}
            >
                <Controller
                    name="reason"
                    control={control}
                    render={({ field }) => (
                        <Input
                            textArea
                            rows={3}
                            maxLength={200}
                            placeholder={t('gym.checkInLog.reasonPlaceholder')}
                            {...field}
                        />
                    )}
                />
            </FormItem>
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    variant="default"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gym.checkInLog.cancel')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('gym.checkInLog.save')}
                </Button>
            </div>
        </Form>
    )
}

export default CorrectionForm
