import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import FormItem from '@/kit/ui/Form/FormItem'
import FormContainer from '@/kit/ui/Form/FormContainer'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import PasswordInput from '@/kit/shared/PasswordInput'
import PasswordRuleErrors from '@/kit/shared/PasswordRuleErrors'
import { UnprocessableEntityError } from '@/core'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type { SecuritySectionProps } from '../../interfaces'
import { PASSWORD_MIN_LENGTH } from '@/configs/passwordPolicy'

const passwordSchema = z
    .object({
        currentPassword: z.string().min(1, 'Current password required'),
        newPassword: z
            .string()
            .min(
                PASSWORD_MIN_LENGTH,
                `Password must be at least ${PASSWORD_MIN_LENGTH} characters`,
            ),
        confirmNewPassword: z.string().min(1, 'Please confirm password'),
    })
    .refine((d) => d.newPassword === d.confirmNewPassword, {
        message: 'Passwords do not match',
        path: ['confirmNewPassword'],
    })

type PasswordFormValues = z.infer<typeof passwordSchema>

const emailSchema = z.object({
    newEmail: z.string().email('Enter a valid email address'),
    password: z.string().min(1, 'Password is required'),
})

type EmailFormValues = z.infer<typeof emailSchema>

// Bare machine codes arrive without a "Code: reason" shape — swap the ones a
// user can hit for readable text (policy entries pass through untouched; the
// shared component strips their "Password.<Rule>:" prefixes).
const friendlyPasswordError = (message: string) =>
    message.includes('Auth.PasswordUnchanged')
        ? 'Choose a different password than the current one'
        : message

const SecuritySection = ({
    isSubmitting,
    onSubmit,
    currentEmail,
    isEmailSubmitting,
    onChangeEmail,
}: SecuritySectionProps) => {
    const {
        register,
        handleSubmit,
        formState: { errors },
        reset,
    } = useForm<PasswordFormValues>({
        resolver: zodResolver(passwordSchema),
    })

    const [passwordRuleErrors, setPasswordRuleErrors] = useState<string[]>([])

    const handleFormSubmit = async (values: PasswordFormValues) => {
        setPasswordRuleErrors([])
        try {
            await onSubmit(values)
            reset()
        } catch (error) {
            // The hook rethrows 422s so field errors can render inline;
            // every other error was already toasted there.
            if (error instanceof UnprocessableEntityError && error.errors) {
                const entries = Object.entries(error.errors)
                const passwordMessages = entries.find(
                    ([field]) => field.toLowerCase() === 'newpassword',
                )?.[1]
                const otherErrors = Object.fromEntries(
                    entries.filter(
                        ([field]) => field.toLowerCase() !== 'newpassword',
                    ),
                )
                if (passwordMessages?.length) {
                    setPasswordRuleErrors(
                        passwordMessages.map(friendlyPasswordError),
                    )
                }
                if (Object.keys(otherErrors).length > 0) {
                    showApiErrorToast(
                        new UnprocessableEntityError(
                            error.message,
                            otherErrors,
                            error.code,
                        ),
                        'Unable to update password',
                    )
                } else if (!passwordMessages?.length) {
                    showApiErrorToast(error, 'Unable to update password')
                }
            } else {
                showApiErrorToast(error, 'Unable to update password')
            }
        }
    }

    const {
        register: registerEmail,
        handleSubmit: handleEmailSubmit,
        formState: { errors: emailErrors },
        reset: resetEmail,
    } = useForm<EmailFormValues>({
        resolver: zodResolver(emailSchema),
    })

    const handleEmailFormSubmit = async (values: EmailFormValues) => {
        try {
            await onChangeEmail(values)
            resetEmail()
        } catch {
            // error toast already shown by the hook — keep the form filled
            // in so the user doesn't have to retype it.
        }
    }

    return (
        <div className="flex flex-col gap-4">
            <AdaptiveCard>
                <h5 className="mb-6">Security</h5>
                <FormContainer>
                    <form onSubmit={handleSubmit(handleFormSubmit)}>
                        <FormItem
                            label="Current Password"
                            invalid={!!errors.currentPassword}
                            errorMessage={errors.currentPassword?.message}
                        >
                            <PasswordInput
                                {...register('currentPassword')}
                                placeholder="Current password"
                            />
                        </FormItem>
                        <FormItem
                            label="New Password"
                            invalid={
                                !!errors.newPassword ||
                                passwordRuleErrors.length > 0
                            }
                            errorMessage={errors.newPassword?.message}
                        >
                            <PasswordInput
                                {...register('newPassword')}
                                placeholder="New password"
                            />
                            <PasswordRuleErrors messages={passwordRuleErrors} />
                        </FormItem>
                        <FormItem
                            label="Confirm New Password"
                            invalid={!!errors.confirmNewPassword}
                            errorMessage={errors.confirmNewPassword?.message}
                        >
                            <PasswordInput
                                {...register('confirmNewPassword')}
                                placeholder="Confirm new password"
                            />
                        </FormItem>
                        <div className="flex justify-end mt-4">
                            <Button
                                type="submit"
                                variant="solid"
                                loading={isSubmitting}
                            >
                                Update Password
                            </Button>
                        </div>
                    </form>
                </FormContainer>
            </AdaptiveCard>

            <AdaptiveCard>
                <h5 className="mb-1">Change Email</h5>
                {currentEmail && (
                    <p className="text-sm text-gray-400 mb-6">
                        Current: {currentEmail}
                    </p>
                )}
                <FormContainer>
                    <form onSubmit={handleEmailSubmit(handleEmailFormSubmit)}>
                        <FormItem
                            label="New Email"
                            invalid={!!emailErrors.newEmail}
                            errorMessage={emailErrors.newEmail?.message}
                        >
                            <Input
                                {...registerEmail('newEmail')}
                                type="email"
                                autoComplete="email"
                                placeholder="New email"
                            />
                        </FormItem>
                        <FormItem
                            label="Current Password"
                            invalid={!!emailErrors.password}
                            errorMessage={emailErrors.password?.message}
                        >
                            <PasswordInput
                                {...registerEmail('password')}
                                placeholder="Current password"
                            />
                        </FormItem>
                        <div className="flex justify-end mt-4">
                            <Button
                                type="submit"
                                variant="solid"
                                loading={isEmailSubmitting}
                            >
                                Update Email
                            </Button>
                        </div>
                    </form>
                </FormContainer>
            </AdaptiveCard>
        </div>
    )
}

export default SecuritySection
