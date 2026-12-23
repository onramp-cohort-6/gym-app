import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Switcher from '@/kit/ui/Switcher'
import { Form, FormItem } from '@/kit/ui/Form'
import OpeningHours from '../OpeningHours'
import type { SpaceFormProps, SpaceFormValues } from '../../interfaces'

const EMPTY: SpaceFormValues = {
    name: '',
    concurrentSessions: '1',
    slotMinutes: '',
    isActive: true,
    hours: [],
}

const isWholeFrom1 = (value: string) => /^[1-9]\d*$/.test(value)

/** Error messages are locale keys, translated where they are shown. `HH:mm` strings compare as text. */
const schema = z.object({
    name: z
        .string()
        .trim()
        .min(1, 'gymSpaces.errors.name')
        .max(100, 'gymSpaces.errors.nameLong'),
    concurrentSessions: z
        .string()
        .refine(isWholeFrom1, 'gymSpaces.errors.concurrent'),
    slotMinutes: z
        .string()
        .refine(
            (v) => v === '' || (isWholeFrom1(v) && Number(v) <= 1440),
            'gymSpaces.errors.slot',
        ),
    isActive: z.boolean(),
    hours: z
        .array(
            z.object({
                dayOfWeek: z.enum([
                    'Sunday',
                    'Monday',
                    'Tuesday',
                    'Wednesday',
                    'Thursday',
                    'Friday',
                    'Saturday',
                ]),
                opensAt: z.string(),
                closesAt: z.string(),
            }),
        )
        .superRefine((hours, context) => {
            hours.forEach((range, index) => {
                const fail = (message: string) =>
                    context.addIssue({
                        code: 'custom',
                        path: [index, 'closesAt'],
                        message,
                    })
                if (!range.opensAt || !range.closesAt) {
                    fail('gymSpaces.errors.time')
                } else if (range.closesAt <= range.opensAt) {
                    fail('gymSpaces.errors.order')
                } else if (
                    hours.some(
                        (other, at) =>
                            at < index &&
                            other.dayOfWeek === range.dayOfWeek &&
                            range.opensAt < other.closesAt &&
                            other.opensAt < range.closesAt,
                    )
                ) {
                    fail('gymSpaces.errors.overlap')
                }
            })
        }),
})

const NUMBER_FIELDS = [
    { name: 'concurrentSessions', label: 'gymSpaces.concurrent' },
    { name: 'slotMinutes', label: 'gymSpaces.slotMinutes' },
] as const

const SpaceForm = ({
    item,
    isSubmitting,
    onSubmit,
    onCancel,
}: SpaceFormProps) => {
    const { t } = useTranslation()
    const {
        control,
        handleSubmit,
        formState: { errors },
    } = useForm<SpaceFormValues>({
        resolver: zodResolver(schema),
        // The list row is the whole space, and the form is mounted anew for each one.
        defaultValues: item
            ? {
                  name: item.name,
                  concurrentSessions: String(item.concurrentSessions),
                  slotMinutes:
                      item.slotMinutes === null ? '' : String(item.slotMinutes),
                  isActive: item.isActive,
                  hours: item.hours,
              }
            : EMPTY,
    })
    const errorText = (key?: string) => (key ? t(key) : undefined)

    return (
        <Form onSubmit={handleSubmit((values) => void onSubmit(values))}>
            <FormItem
                label={t('gymSpaces.name')}
                invalid={Boolean(errors.name)}
                errorMessage={errorText(errors.name?.message)}
            >
                <Controller
                    name="name"
                    control={control}
                    render={({ field }) => <Input {...field} />}
                />
            </FormItem>
            {NUMBER_FIELDS.map(({ name, label }) => (
                <FormItem
                    key={name}
                    label={t(label)}
                    invalid={Boolean(errors[name])}
                    errorMessage={errorText(errors[name]?.message)}
                >
                    <Controller
                        name={name}
                        control={control}
                        render={({ field }) => (
                            <Input
                                inputMode="numeric"
                                placeholder={
                                    name === 'slotMinutes'
                                        ? t('gymSpaces.slotHint')
                                        : undefined
                                }
                                {...field}
                            />
                        )}
                    />
                </FormItem>
            ))}
            <FormItem label={t('gymSpaces.active')}>
                <Controller
                    name="isActive"
                    control={control}
                    render={({ field }) => (
                        <Switcher
                            checked={field.value}
                            onChange={(checked) => field.onChange(checked)}
                        />
                    )}
                />
            </FormItem>
            <OpeningHours control={control} errors={errors} />
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    variant="default"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gymSpaces.cancel')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('gymSpaces.save')}
                </Button>
            </div>
        </Form>
    )
}

export default SpaceForm
