import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import { apiRequestMfaReset } from '@/infrastructure/api/mfaApi'
import { ApiError } from '@/core'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { MfaResetFormProps } from '../interfaces'

type MfaResetFormSchema = {
    identifier: string
}

const MfaResetForm = ({
    initialIdentifier,
    requested,
    onRequested,
    setMessage,
    children,
}: MfaResetFormProps) => {
    const { t } = useTranslation()
    const [isSubmitting, setSubmitting] = useState(false)

    // Email OR username, non-empty only: the backend decides what it is and never says whether it exists.
    const validationSchema = z.object({
        identifier: z
            .string()
            .trim()
            .min(1, { message: t('policy.mfaReset.identifierRequired') }),
    })

    const {
        handleSubmit,
        formState: { errors },
        control,
    } = useForm<MfaResetFormSchema>({
        resolver: zodResolver(validationSchema),
        defaultValues: { identifier: initialIdentifier },
    })

    const onRequest = async (values: MfaResetFormSchema) => {
        setSubmitting(true)
        try {
            await apiRequestMfaReset(values.identifier.trim())
            onRequested()
        } catch (error) {
            if (
                error instanceof ApiError &&
                error.code === 'Feature.Disabled'
            ) {
                setMessage(t('policy.mfaReset.unavailable'))
            } else if (error instanceof ApiError && error.status === 429) {
                setMessage(t('policy.mfaReset.tooManyAttempts'))
            } else {
                setMessage(t('policy.mfaReset.requestFailed'))
            }
        } finally {
            setSubmitting(false)
        }
    }

    if (requested) return <>{children}</>

    return (
        <Form onSubmit={handleSubmit(onRequest)}>
            <FormItem
                label={t('policy.mfaReset.identifierLabel')}
                invalid={Boolean(errors.identifier)}
                errorMessage={errors.identifier?.message}
            >
                <Controller
                    name="identifier"
                    control={control}
                    render={({ field }) => (
                        <Input
                            type="text"
                            placeholder={t('policy.mfaReset.identifierLabel')}
                            autoComplete="username"
                            {...field}
                        />
                    )}
                />
            </FormItem>
            <Button block loading={isSubmitting} variant="solid" type="submit">
                {isSubmitting
                    ? t('policy.mfaReset.requesting')
                    : t('policy.mfaReset.request')}
            </Button>
        </Form>
    )
}

export default MfaResetForm
