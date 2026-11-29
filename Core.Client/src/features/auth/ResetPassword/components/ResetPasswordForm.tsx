import { useState } from 'react'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import OtpInput from '@/kit/shared/OtpInput'
import PasswordInput from '@/kit/shared/PasswordInput'
import PasswordRuleErrors from '@/kit/shared/PasswordRuleErrors'
import { apiResetPassword } from '@/infrastructure/api/AuthService'
import { ApiError, UnprocessableEntityError } from '@/core'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { CommonProps } from '@/kit/types/common'

interface ResetPasswordFormProps extends CommonProps {
    resetComplete: boolean
    initialIdentifier?: string
    setResetComplete?: (complete: boolean) => void
    setMessage?: (message: string) => void
}

type ResetPasswordFormSchema = {
    identifier: string
    code: string
    newPassword: string
    confirmPassword: string
}

const validationSchema = z
    .object({
        identifier: z
            .string()
            .trim()
            .min(1, { message: 'Enter your email or username' }),
        code: z
            .string()
            .regex(/^\d{6}$/, { message: 'Enter the 6-digit code' }),
        newPassword: z.string().min(1, 'Please enter your password'),
        confirmPassword: z.string().min(1, 'Confirm Password Required'),
    })
    .refine((data) => data.newPassword === data.confirmPassword, {
        message: 'Your passwords do not match',
        path: ['confirmPassword'],
    })

// The API reports 422 field errors keyed by the command's property names (PascalCase) -
// normalise them onto the form's camelCase field names. The reset field is NewPassword.
const fieldNameMap: Record<string, keyof ResetPasswordFormSchema> = {
    newpassword: 'newPassword',
    password: 'newPassword',
    code: 'code',
    identifier: 'identifier',
}

const ResetPasswordForm = (props: ResetPasswordFormProps) => {
    const [isSubmitting, setSubmitting] = useState<boolean>(false)
    // One 422 entry per broken password rule - kept as a list so the field shows them all.
    const [passwordRuleErrors, setPasswordRuleErrors] = useState<string[]>([])

    const {
        className,
        setMessage,
        setResetComplete,
        resetComplete,
        initialIdentifier = '',
        children,
    } = props

    const {
        handleSubmit,
        formState: { errors },
        control,
        reset,
    } = useForm<ResetPasswordFormSchema>({
        resolver: zodResolver(validationSchema),
        defaultValues: {
            identifier: initialIdentifier,
            code: '',
            newPassword: '',
            confirmPassword: '',
        },
    })

    const onResetPassword = async (values: ResetPasswordFormSchema) => {
        setPasswordRuleErrors([])
        setMessage?.('')
        setSubmitting(true)
        try {
            await apiResetPassword<null>({
                identifier: values.identifier.trim(),
                code: values.code,
                newPassword: values.newPassword,
            })
            setResetComplete?.(true)
        } catch (error) {
            if (error instanceof UnprocessableEntityError && error.errors) {
                const leftover: string[] = []
                for (const [field, messages] of Object.entries(error.errors)) {
                    const target = fieldNameMap[field.toLowerCase()]
                    if (target === 'newPassword') {
                        setPasswordRuleErrors(messages)
                    } else {
                        leftover.push(...messages)
                    }
                }
                if (leftover.length > 0) setMessage?.(leftover.join(' '))
            } else if (
                error instanceof ApiError &&
                error.code === 'Auth.InvalidResetCode'
            ) {
                setMessage?.(
                    'That code is invalid or has expired. Request a new one.',
                )
                reset({ ...values, code: '' })
            } else if (
                error instanceof ApiError &&
                error.code === 'Feature.Disabled'
            ) {
                setMessage?.(
                    'Password reset by email is not available right now.',
                )
            } else if (error instanceof ApiError && error.status === 429) {
                setMessage?.('Too many attempts. Wait a minute and try again.')
            } else {
                setMessage?.('Could not reset the password. Try again.')
            }
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <div className={className}>
            {!resetComplete ? (
                <Form onSubmit={handleSubmit(onResetPassword)}>
                    <FormItem
                        label="Email or username"
                        invalid={Boolean(errors.identifier)}
                        errorMessage={errors.identifier?.message}
                    >
                        <Controller
                            name="identifier"
                            control={control}
                            render={({ field }) => (
                                <Input
                                    type="text"
                                    autoComplete="username"
                                    placeholder="Email or username"
                                    {...field}
                                />
                            )}
                        />
                    </FormItem>
                    <FormItem
                        label="Code from the email"
                        invalid={Boolean(errors.code)}
                        errorMessage={errors.code?.message}
                    >
                        <Controller
                            name="code"
                            control={control}
                            render={({ field }) => (
                                <OtpInput
                                    length={6}
                                    invalid={Boolean(errors.code)}
                                    value={field.value}
                                    onChange={field.onChange}
                                />
                            )}
                        />
                    </FormItem>
                    <FormItem
                        label="New password"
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
                                    autoComplete="new-password"
                                    placeholder="••••••••••••"
                                    {...field}
                                />
                            )}
                        />
                        <PasswordRuleErrors messages={passwordRuleErrors} />
                    </FormItem>
                    <FormItem
                        label="Confirm password"
                        invalid={Boolean(errors.confirmPassword)}
                        errorMessage={errors.confirmPassword?.message}
                    >
                        <Controller
                            name="confirmPassword"
                            control={control}
                            render={({ field }) => (
                                <PasswordInput
                                    autoComplete="new-password"
                                    placeholder="Confirm password"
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
                        {isSubmitting ? 'Saving...' : 'Set new password'}
                    </Button>
                </Form>
            ) : (
                <>{children}</>
            )}
        </div>
    )
}

export default ResetPasswordForm
