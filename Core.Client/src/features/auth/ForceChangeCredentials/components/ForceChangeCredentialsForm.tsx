import { useState } from 'react'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import PasswordInput from '@/kit/shared/PasswordInput'
import PasswordRuleErrors from '@/kit/shared/PasswordRuleErrors'
import { useAuth } from '@/auth'
import { apiChangeInitialCredentials } from '@/infrastructure/api/accountApi'
import { ApiError, UnprocessableEntityError } from '@/core'
import {
    usernameRuleRefinement,
    USERNAME_ERROR_CODE_PREFIX,
} from '@/utils/usernameRules'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { CommonProps } from '@/kit/types/common'
import { PASSWORD_MIN_LENGTH } from '@/configs/passwordPolicy'

interface ForceChangeCredentialsFormProps extends CommonProps {
    setMessage?: (message: string) => void
}

type ForceChangeCredentialsFormSchema = {
    newEmail: string
    newUsername: string
    currentPassword: string
    newPassword: string
    confirmNewPassword: string
}

// Mirrors the backend PasswordPolicy (appsettings.json): min 8 + upper/lower/
// digit/special — keep the two in sync or the API will reject what passes here.
const validationSchema = z
    .object({
        newEmail: z.email({ message: 'Please enter a valid email' }),
        newUsername: z
            .string()
            .trim()
            .min(1, { message: 'Please enter your username' })
            .superRefine(usernameRuleRefinement),
        currentPassword: z
            .string()
            .min(1, { message: 'Please enter your current password' }),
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
        confirmNewPassword: z
            .string()
            .min(1, { message: 'Please confirm your new password' }),
    })
    .refine((data) => data.newPassword === data.confirmNewPassword, {
        message: 'Passwords do not match',
        path: ['confirmNewPassword'],
    })
    .refine((data) => data.newPassword !== data.currentPassword, {
        message: 'Choose a different password than the current one',
        path: ['newPassword'],
    })

// The API reports 422 field errors keyed by the request's property names
// (PascalCase) — normalise them onto the form's camelCase field names.
const fieldNameMap: Record<string, keyof ForceChangeCredentialsFormSchema> = {
    newemail: 'newEmail',
    newusername: 'newUsername',
    // Some Username.* field errors may arrive keyed `Username` rather than `NewUsername`.
    username: 'newUsername',
    currentpassword: 'currentPassword',
    newpassword: 'newPassword',
}

// Some field errors arrive as machine codes rather than prose — swap them
// for readable text before pinning them on the field.
const friendlyFieldError = (message?: string) => {
    if (message?.includes('Auth.EmailUnchanged')) {
        return 'Choose a different email than the current one'
    }
    if (message?.includes('Auth.UsernameUnchanged')) {
        return 'Choose a different username'
    }
    if (message?.includes('Auth.PasswordUnchanged')) {
        return 'Choose a different password than the current one'
    }
    return message || 'Invalid value'
}

const ForceChangeCredentialsForm = (props: ForceChangeCredentialsFormProps) => {
    const [isSubmitting, setSubmitting] = useState<boolean>(false)
    // The backend emits one 422 entry per broken password rule — kept as a
    // list so the field can show them all, not just the first.
    const [passwordRuleErrors, setPasswordRuleErrors] = useState<string[]>([])

    const { className, setMessage } = props

    const {
        handleSubmit,
        formState: { errors },
        control,
        setError,
    } = useForm<ForceChangeCredentialsFormSchema>({
        defaultValues: {
            newEmail: '',
            newUsername: '',
            currentPassword: '',
            newPassword: '',
            confirmNewPassword: '',
        },
        resolver: zodResolver(validationSchema),
    })

    const { completeCredentialsChange } = useAuth()

    const onSubmit = async (values: ForceChangeCredentialsFormSchema) => {
        setSubmitting(true)
        setPasswordRuleErrors([])
        try {
            // One atomic call — the backend rotates email and password
            // together so a partial change can't leave the account split.
            await apiChangeInitialCredentials({
                newEmail: values.newEmail,
                newUsername: values.newUsername,
                currentPassword: values.currentPassword,
                newPassword: values.newPassword,
            })
            await completeCredentialsChange()
        } catch (err) {
            // Username.Taken (409) / Username.Invalid|Reserved (422) pin to
            // the field — backend message as is, suggestions included.
            const usernameCodeMessage =
                err instanceof ApiError &&
                err.code?.startsWith(USERNAME_ERROR_CODE_PREFIX)
                    ? err.message
                    : null
            if (usernameCodeMessage) {
                setError('newUsername', { message: usernameCodeMessage })
            }
            if (err instanceof UnprocessableEntityError && err.errors) {
                // Validation failure — pin each error on its field; anything
                // unmapped falls through to the page-level alert.
                const leftover: string[] = []
                for (const [field, messages] of Object.entries(err.errors)) {
                    const target = fieldNameMap[field.toLowerCase()]
                    if (target === 'newPassword') {
                        setPasswordRuleErrors(messages.map(friendlyFieldError))
                    } else if (target) {
                        setError(target, {
                            message: friendlyFieldError(messages[0]),
                        })
                    } else {
                        leftover.push(...messages)
                    }
                }
                if (leftover.length > 0) {
                    setMessage?.(leftover.join(' '))
                }
            } else if (!usernameCodeMessage) {
                setMessage?.(
                    err instanceof Error
                        ? err.message
                        : 'Unable to update credentials',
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
                    label="New email"
                    invalid={Boolean(errors.newEmail)}
                    errorMessage={errors.newEmail?.message}
                >
                    <Controller
                        name="newEmail"
                        control={control}
                        render={({ field }) => (
                            <Input
                                type="email"
                                placeholder="New email"
                                autoComplete="off"
                                {...field}
                            />
                        )}
                    />
                </FormItem>
                <FormItem
                    label="New username"
                    invalid={Boolean(errors.newUsername)}
                    errorMessage={errors.newUsername?.message}
                >
                    <Controller
                        name="newUsername"
                        control={control}
                        render={({ field }) => (
                            <Input
                                placeholder="New username"
                                autoComplete="off"
                                {...field}
                            />
                        )}
                    />
                </FormItem>
                <FormItem
                    label="Current password"
                    invalid={Boolean(errors.currentPassword)}
                    errorMessage={errors.currentPassword?.message}
                >
                    <Controller
                        name="currentPassword"
                        control={control}
                        render={({ field }) => (
                            <PasswordInput
                                type="text"
                                placeholder="Current password"
                                autoComplete="off"
                                {...field}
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
                                type="text"
                                placeholder="New password"
                                autoComplete="off"
                                {...field}
                            />
                        )}
                    />
                    <PasswordRuleErrors messages={passwordRuleErrors} />
                </FormItem>
                <FormItem
                    label="Confirm new password"
                    invalid={Boolean(errors.confirmNewPassword)}
                    errorMessage={errors.confirmNewPassword?.message}
                    className="mb-8"
                >
                    <Controller
                        name="confirmNewPassword"
                        control={control}
                        render={({ field }) => (
                            <PasswordInput
                                type="text"
                                placeholder="Confirm new password"
                                autoComplete="off"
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
                    {isSubmitting ? 'Updating...' : 'Update credentials'}
                </Button>
            </Form>
        </div>
    )
}

export default ForceChangeCredentialsForm
