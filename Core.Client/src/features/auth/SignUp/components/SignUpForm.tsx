import { useState } from 'react'
import Input from '@/kit/ui/Input'
import PasswordInput from '@/kit/shared/PasswordInput'
import PasswordRuleErrors from '@/kit/shared/PasswordRuleErrors'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import { useAuth } from '@/auth'
import { apiSignUp } from '@/infrastructure/api/AuthService'
import { ApiError, UnprocessableEntityError } from '@/core'
import {
    optionalUsernameSchema,
    USERNAME_ERROR_CODE_PREFIX,
} from '@/utils/usernameRules'
import { useTranslation } from 'react-i18next'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { CommonProps } from '@/kit/types/common'

interface SignUpFormProps extends CommonProps {
    disableSubmit?: boolean
    setMessage?: (message: string) => void
}

type SignUpFormSchema = {
    firstName: string
    lastName: string
    password: string
    email: string
    username?: string
    confirmPassword: string
}

const validationSchema = z
    .object({
        email: z.email({ message: 'Please enter a valid email' }),
        username: optionalUsernameSchema,
        firstName: z
            .string()
            .trim()
            .min(1, { message: 'Please enter your first name' })
            .max(100, {
                message: 'First name must be 100 characters or fewer',
            }),
        lastName: z
            .string()
            .trim()
            .min(1, { message: 'Please enter your last name' })
            .max(100, {
                message: 'Last name must be 100 characters or fewer',
            }),
        password: z.string().min(1, { message: 'Password required' }),
        confirmPassword: z
            .string()
            .min(1, { message: 'Confirm Password Required' }),
    })
    .refine((data) => data.password === data.confirmPassword, {
        message: 'Password not match',
        path: ['confirmPassword'],
    })

// The API reports 422 field errors keyed by the command's property names
// (PascalCase) — normalise them onto the form's camelCase field names.
const fieldNameMap: Record<string, keyof SignUpFormSchema> = {
    email: 'email',
    password: 'password',
    firstname: 'firstName',
    lastname: 'lastName',
    username: 'username',
}

const SignUpForm = (props: SignUpFormProps) => {
    const { disableSubmit = false, className, setMessage } = props

    const [isSubmitting, setSubmitting] = useState<boolean>(false)
    // One 422 entry per broken password rule — kept as a list so the field
    // can show them all, not just the first.
    const [passwordRuleErrors, setPasswordRuleErrors] = useState<string[]>([])

    const { signIn } = useAuth()
    const { t } = useTranslation()

    const {
        handleSubmit,
        formState: { errors },
        control,
        setError,
    } = useForm<SignUpFormSchema>({
        resolver: zodResolver(validationSchema),
    })

    const onSignUp = async (values: SignUpFormSchema) => {
        const { firstName, lastName, password, email, username } = values

        if (disableSubmit) return

        setSubmitting(true)
        setPasswordRuleErrors([])
        try {
            // Called directly rather than via useAuth().signUp so the 422
            // field errors stay reachable — the context wrapper flattens
            // them into the generic "Validation failed." message.
            await apiSignUp({
                email,
                password,
                firstName,
                lastName,
                username: username || undefined,
            })

            toast.push(
                <Notification title="Account created" type="success" />,
                {
                    placement: 'top-center',
                },
            )

            // Register returns no token — sign in with the same credentials.
            // signIn owns the navigation (home, or the MFA/credentials
            // detours if either ever applies to a fresh account).
            const result = await signIn({ identifier: email, password })
            if (result?.status === 'failed') {
                setMessage?.(
                    `Account created, but we couldn't sign you in: ${result.message}`,
                )
            }
        } catch (err) {
            // Username.Taken (409) / Username.Invalid|Reserved (422) — pin the
            // backend message on the field as is (taken's already ends with
            // up to three suggestions).
            const usernameCodeMessage =
                err instanceof ApiError &&
                err.code?.startsWith(USERNAME_ERROR_CODE_PREFIX)
                    ? err.message
                    : null
            if (usernameCodeMessage) {
                setError('username', { message: usernameCodeMessage })
            }
            if (err instanceof UnprocessableEntityError && err.errors) {
                // Validation failure — pin each error on its field; anything
                // unmapped falls through to the page-level alert.
                const leftover: string[] = []
                for (const [field, messages] of Object.entries(err.errors)) {
                    const target = fieldNameMap[field.toLowerCase()]
                    if (target === 'password') {
                        setPasswordRuleErrors(messages)
                    } else if (target) {
                        setError(target, { message: messages[0] })
                    } else {
                        leftover.push(...messages)
                    }
                }
                if (leftover.length > 0) {
                    setMessage?.(leftover.join(' '))
                }
            } else if (!usernameCodeMessage) {
                setMessage?.(
                    err instanceof Error ? err.message : 'Unable to sign up',
                )
            }
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <div className={className}>
            <Form onSubmit={handleSubmit(onSignUp)}>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                    <FormItem
                        label="First name"
                        invalid={Boolean(errors.firstName)}
                        errorMessage={errors.firstName?.message}
                    >
                        <Controller
                            name="firstName"
                            control={control}
                            render={({ field }) => (
                                <Input
                                    type="text"
                                    placeholder="First name"
                                    autoComplete="off"
                                    {...field}
                                />
                            )}
                        />
                    </FormItem>
                    <FormItem
                        label="Last name"
                        invalid={Boolean(errors.lastName)}
                        errorMessage={errors.lastName?.message}
                    >
                        <Controller
                            name="lastName"
                            control={control}
                            render={({ field }) => (
                                <Input
                                    type="text"
                                    placeholder="Last name"
                                    autoComplete="off"
                                    {...field}
                                />
                            )}
                        />
                    </FormItem>
                </div>
                <FormItem
                    label="Email"
                    invalid={Boolean(errors.email)}
                    errorMessage={errors.email?.message}
                >
                    <Controller
                        name="email"
                        control={control}
                        render={({ field }) => (
                            <Input
                                type="email"
                                placeholder="Email"
                                autoComplete="off"
                                {...field}
                            />
                        )}
                    />
                </FormItem>
                <FormItem
                    label={t('username.label')}
                    invalid={Boolean(errors.username)}
                    errorMessage={errors.username?.message}
                >
                    <Controller
                        name="username"
                        control={control}
                        render={({ field }) => (
                            <Input
                                type="text"
                                placeholder={t('username.label')}
                                autoComplete="off"
                                {...field}
                            />
                        )}
                    />
                    <p className="text-xs text-gray-400 mt-1">
                        {t('username.hint')}
                    </p>
                </FormItem>
                <FormItem
                    label="Password"
                    invalid={
                        Boolean(errors.password) ||
                        passwordRuleErrors.length > 0
                    }
                    errorMessage={errors.password?.message}
                >
                    <Controller
                        name="password"
                        control={control}
                        render={({ field }) => (
                            <PasswordInput
                                autoComplete="off"
                                placeholder="Password"
                                {...field}
                            />
                        )}
                    />
                    <PasswordRuleErrors messages={passwordRuleErrors} />
                </FormItem>
                <FormItem
                    label="Confirm Password"
                    invalid={Boolean(errors.confirmPassword)}
                    errorMessage={errors.confirmPassword?.message}
                >
                    <Controller
                        name="confirmPassword"
                        control={control}
                        render={({ field }) => (
                            <PasswordInput
                                autoComplete="off"
                                placeholder="Confirm Password"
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
                    {isSubmitting ? 'Creating Account...' : 'Sign Up'}
                </Button>
            </Form>
        </div>
    )
}

export default SignUpForm
