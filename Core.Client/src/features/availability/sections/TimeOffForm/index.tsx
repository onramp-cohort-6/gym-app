import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import Button from '@/kit/ui/Button'
import DatePicker from '@/kit/ui/DatePicker'
import Input from '@/kit/ui/Input'
import { Form, FormItem } from '@/kit/ui/Form'
import type { TimeOffFormProps, TimeOffFormValues } from '../../interfaces'

const TimeOffForm = ({
    isSubmitting,
    onSubmit,
    onCancel,
}: TimeOffFormProps) => {
    const { t } = useTranslation()
    const required = t('availability.errors.missing')
    const schema = z
        .object({
            startsAt: z
                .date()
                .nullable()
                .refine((value) => value !== null, required),
            endsAt: z
                .date()
                .nullable()
                .refine((value) => value !== null, required),
            reason: z.string().max(500),
        })
        .refine(
            ({ startsAt, endsAt }) => !startsAt || !endsAt || endsAt > startsAt,
            { path: ['endsAt'], message: t('availability.errors.order') },
        )
    const {
        control,
        handleSubmit,
        formState: { errors },
    } = useForm<TimeOffFormValues>({
        resolver: zodResolver(schema),
        defaultValues: { startsAt: null, endsAt: null, reason: '' },
    })

    return (
        <Form onSubmit={handleSubmit((values) => void onSubmit(values))}>
            {(['startsAt', 'endsAt'] as const).map((name) => (
                <FormItem
                    key={name}
                    label={t(
                        name === 'startsAt'
                            ? 'availability.from'
                            : 'availability.to',
                    )}
                    invalid={Boolean(errors[name])}
                    errorMessage={errors[name]?.message}
                >
                    <Controller
                        name={name}
                        control={control}
                        render={({ field }) => (
                            <DatePicker.DateTimepicker
                                amPm={false}
                                inputFormat="D MMM YYYY, HH:mm"
                                value={field.value}
                                onChange={field.onChange}
                            />
                        )}
                    />
                </FormItem>
            ))}
            <FormItem
                label={t('availability.reason')}
                invalid={Boolean(errors.reason)}
                errorMessage={errors.reason?.message}
            >
                <Controller
                    name="reason"
                    control={control}
                    render={({ field }) => (
                        <Input textArea rows={3} {...field} />
                    )}
                />
            </FormItem>
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('availability.cancel')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('availability.save')}
                </Button>
            </div>
        </Form>
    )
}

export default TimeOffForm
