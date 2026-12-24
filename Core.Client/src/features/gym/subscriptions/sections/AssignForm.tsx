import { Controller, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useTranslation } from 'react-i18next'
import AsyncSelect from 'react-select/async'
import { showMoney } from '@/features/gym/members/format'
import { toGymDate } from '@/features/gym/check-in-log/dates'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import { Form, FormItem } from '@/kit/ui/Form'
import type {
    AssignFormProps,
    AssignFormValues,
    MemberOption,
} from '../interfaces'

/** Gives a member a plan. The server creates the due: the plan's price minus the discount. */
const AssignForm = ({
    plans,
    plansFailed,
    loadMembers,
    lookupError,
    today,
    currency,
    isSubmitting,
    onSubmit,
    onCancel,
}: AssignFormProps) => {
    const { t } = useTranslation()

    const schema = z
        .object({
            userId: z.string().min(1, t('gym.subscriptions.memberError')),
            planId: z.string().min(1, t('gym.subscriptions.planError')),
            startsOn: z.string().min(1, t('gym.subscriptions.startsOnError')),
            discount: z
                .string()
                .regex(
                    /^(\d{1,9}(\.\d{1,2})?)?$/,
                    t('gym.subscriptions.discountError'),
                ),
        })
        .refine(
            ({ planId, discount }) => {
                const plan = plans.find((p) => p.id === planId)
                return !plan || Number(discount) <= plan.price
            },
            {
                path: ['discount'],
                message: t('gym.subscriptions.discountTooHigh'),
            },
        )

    const {
        control,
        handleSubmit,
        formState: { errors },
    } = useForm<AssignFormValues>({
        resolver: zodResolver(schema),
        defaultValues: {
            userId: '',
            planId: '',
            startsOn: today,
            discount: '',
        },
    })

    const save = (values: AssignFormValues) =>
        void onSubmit({
            userId: values.userId,
            planId: values.planId,
            startsOn: toGymDate(values.startsOn),
            discountAmount: values.discount ? Number(values.discount) : null,
        })

    const planOptions = plans.map((plan) => ({
        value: plan.id,
        label: `${plan.name} (${showMoney(plan.price, currency)})`,
    }))

    return (
        // The messages below are ours; the browser's own number checks would block the form first.
        <Form noValidate onSubmit={handleSubmit(save)}>
            <FormItem
                label={t('gym.subscriptions.member')}
                invalid={Boolean(errors.userId) || Boolean(lookupError)}
                errorMessage={lookupError || errors.userId?.message}
            >
                <Controller
                    name="userId"
                    control={control}
                    render={({ field }) => (
                        <Select<MemberOption>
                            componentAs={AsyncSelect}
                            loadOptions={loadMembers}
                            aria-label={t('gym.subscriptions.member')}
                            placeholder={t('gym.subscriptions.searchMember')}
                            // The open list covers the message under the field, so an error shows here too.
                            noOptionsMessage={({ inputValue }) =>
                                lookupError ||
                                t(
                                    inputValue.trim().length < 2
                                        ? 'gym.subscriptions.typeToSearch'
                                        : 'gym.subscriptions.noMembers',
                                )
                            }
                            onChange={(option) =>
                                field.onChange(option?.value ?? '')
                            }
                        />
                    )}
                />
            </FormItem>
            <FormItem
                label={t('gym.subscriptions.plan')}
                invalid={Boolean(errors.planId) || plansFailed}
                errorMessage={
                    plansFailed
                        ? t('gym.plans.loadFailed')
                        : errors.planId?.message
                }
            >
                <Controller
                    name="planId"
                    control={control}
                    render={({ field }) => (
                        <Select
                            aria-label={t('gym.subscriptions.plan')}
                            placeholder={t('gym.subscriptions.choosePlan')}
                            noOptionsMessage={() =>
                                t('gym.subscriptions.noPlans')
                            }
                            options={planOptions}
                            value={planOptions.find(
                                (o) => o.value === field.value,
                            )}
                            onChange={(option) =>
                                field.onChange(option?.value ?? '')
                            }
                        />
                    )}
                />
            </FormItem>
            <FormItem
                label={t('gym.subscriptions.startsOn')}
                invalid={Boolean(errors.startsOn)}
                errorMessage={errors.startsOn?.message}
            >
                <Controller
                    name="startsOn"
                    control={control}
                    render={({ field }) => <Input type="date" {...field} />}
                />
            </FormItem>
            <FormItem
                label={
                    currency
                        ? `${t('gym.subscriptions.discount')} (${currency})`
                        : t('gym.subscriptions.discount')
                }
                invalid={Boolean(errors.discount)}
                errorMessage={errors.discount?.message}
            >
                <Controller
                    name="discount"
                    control={control}
                    render={({ field }) => (
                        <Input {...field} type="number" min={0} step={0.01} />
                    )}
                />
            </FormItem>
            <p>{t('gym.subscriptions.dueNote')}</p>
            <div className="flex justify-end gap-2 mt-6">
                <Button
                    type="button"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gym.subscriptions.back')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('gym.subscriptions.assign')}
                </Button>
            </div>
        </Form>
    )
}

export default AssignForm
