import { useState } from 'react'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import PasswordInput from '@/kit/shared/PasswordInput'
import PasswordRuleErrors from '@/kit/shared/PasswordRuleErrors'
import { useAuth } from '@/auth'
import { apiUpdateAccountSecurity } from '@/infrastructure/api/accountApi'
import { UnprocessableEntityError } from '@/core'
import i18n from '@/locales'
import { useTranslation } from 'react-i18next'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { CommonProps } from '@/kit/types/common'
import { PASSWORD_MIN_LENGTH } from '@/configs/passwordPolicy'

interface ForceChangePasswordFormProps extends CommonProps {
    setMessage?: (message: string) => void
}

type ForceChangePasswordFormSchema = {
    currentPassword: string
    newPassword: string
    confirmNewPassword: string
}

// Mirrors the backend PasswordPolicy (min 8 + upper/lower/digit/special); the backend
// stays the final judge and reports one entry per broken rule on 422.
const validationSchema = z
    .object({
        currentPassword: z.string().min(1, {
            error: () => i18n.t('forcePassword.currentRequired'),
        }),
        newPassword: z
            .string()
            .min(PASSWORD_MIN_LENGTH, {
                message: `Password must be at least ${PASSWORD_MIN_LENGTH} characters`,
            })
            .regex(/[A-Z]/, {
                message: 'Password must contain an uppercase letter',
            })
            .regex(/[a-z]/, {
                message: 'Password must contain a lowercase letter',
            })
            .regex(/[0-9]/, { message: 'Password must contain a digit' })
            .regex(/[^a-zA-Z0-9]/, {
                message: 'Password must contain a special character',
            }),
        confirmNewPassword: z.string().min(1, {
            error: () => i18n.t('forcePassword.confirmRequired'),
        }),
    })
    .refine((data) => data.newPassword === data.confirmNewPassword, {
        error: () => i18n.t('forcePassword.mismatch'),
        path: ['confirmNewPassword'],
    })
    .refine((data) => data.newPassword !== data.currentPassword, {
        error: () => i18n.t('forcePassword.mustDiffer'),
        path: ['newPassword'],
    })

const ForceChangePasswordForm = (props: ForceChangePasswordFormProps) => {
    const [isSubmitting, setSubmitting] = useState<boolean>(false)
    const [passwordRuleErrors, setPasswordRuleErrors] = useState<string[]>([])
    const { t } = useTranslation()

    const { className, setMessage } = props

    const {
        handleSubmit,
        formState: { errors },
        control,
        setError,
    } = useForm<ForceChangePasswordFormSchema>({
        defaultValues: {
            currentPassword: '',
            newPassword: '',
            confirmNewPassword: '',
        },
        resolver: zodResolver(validationSchema),
    })

    // Re-uses the credentials-change completion: refresh the token so the
    // must_change_password claim clears, reload the profile, enter the app.
    const { completeCredentialsChange } = useAuth()

    const onSubmit = async (values: ForceChangePasswordFormSchema) => {
        setSubmitting(true)
        setPasswordRuleErrors([])
        try {
            await apiUpdateAccountSecurity(values)
            await completeCredentialsChange()
        } catch (err) {
            if (err instanceof UnprocessableEntityError && err.errors) {
                const leftover: string[] = []
                for (const [field, messages] of Object.entries(err.errors)) {
                    const key = field.toLowerCase()
                    if (key === 'newpassword') {
                        setPasswordRuleErrors(
                            messages.map((m) =>
                                m.includes('Auth.PasswordUnchanged')
                                    ? t('forcePassword.mustDiffer')
                                    : m,
                            ),
                        )
                    } else if (key === 'currentpassword') {
                        setError('currentPassword', { message: messages[0] })
                    } else {
                        leftover.push(...messages)
                    }
                }
                if (leftover.length > 0) setMessage?.(leftover.join(' '))
            } else {
                setMessage?.(
                    err instanceof Error
                        ? err.message
                        : t('forcePassword.failed'),
                )
            }
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <div className={className}>
            <Form onSubmit={handleSubmit(onSubmit)}>
                <FormItem
                    label={t('forcePassword.current')}
                    invalid={Boolean(errors.currentPassword)}
                    errorMessage={errors.currentPassword?.message}
                >
                    <Controller
                        name="currentPassword"
                        control={control}
                        render={({ field }) => (
                            <PasswordInput
                                placeholder={t('forcePassword.current')}
                                autoComplete="current-password"
                                {...field}
                            />
                        )}
                    />
                </FormItem>
                <FormItem
                    label={t('forcePassword.new')}
                    invalid={
                        Boolean(errors.newPassword) ||
                        passwordRuleErrors.length > 0
                    }
                    errorMessage={errors.newPassword?.message}
                >
                    <Controller
                        name="newPassword"
                        control={control}
                        render={({ field }) => (
                            <PasswordInput
                                placeholder={t('forcePassword.new')}
                                autoComplete="new-password"
                                {...field}
                            />
                        )}
                    />
                    <PasswordRuleErrors messages={passwordRuleErrors} />
                </FormItem>
                <FormItem
                    label={t('forcePassword.confirm')}
                    invalid={Boolean(errors.confirmNewPassword)}
                    errorMessage={errors.confirmNewPassword?.message}
                    className="mb-8"
                >
                    <Controller
                        name="confirmNewPassword"
                        control={control}
                        render={({ field }) => (
                            <PasswordInput
                                placeholder={t('forcePassword.confirm')}
                                autoComplete="new-password"
                                {...field}
                            />
                        )}
                    />
                </FormItem>
                <Button
                    block
                    loading={isSubmitting}
                    variant="solid"
                    type="submit"
                >
                    {isSubmitting
                        ? t('forcePassword.updating')
                        : t('forcePassword.submit')}
                </Button>
            </Form>
        </div>
    )
}

export default ForceChangePasswordForm
