import { useState } from 'react'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import { apiForgotPassword } from '@/infrastructure/api/AuthService'
import { ApiError } from '@/core'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { CommonProps } from '@/kit/types/common'

interface ForgotPasswordFormProps extends CommonProps {
    requested: boolean
    /** Called with the typed identifier once the request was accepted (always, for any account). */
    onRequested?: (identifier: string) => void
    setMessage?: (message: string) => void
}

type ForgotPasswordFormSchema = {
    identifier: string
}

// Email OR username, non-empty only: the backend decides what it is and never says whether it exists.
const validationSchema = z.object({
    identifier: z
        .string()
        .trim()
        .min(1, { message: 'Enter your email or username' }),
})

const ForgotPasswordForm = (props: ForgotPasswordFormProps) => {
    const [isSubmitting, setSubmitting] = useState<boolean>(false)

    const { className, setMessage, onRequested, requested, children } = props

    const {
        handleSubmit,
        formState: { errors },
        control,
    } = useForm<ForgotPasswordFormSchema>({
        resolver: zodResolver(validationSchema),
        defaultValues: { identifier: '' },
    })

    const onForgotPassword = async (values: ForgotPasswordFormSchema) => {
        const identifier = values.identifier.trim()
        setSubmitting(true)
        try {
            await apiForgotPassword<null>({ identifier })
            onRequested?.(identifier)
        } catch (error) {
            if (
                error instanceof ApiError &&
                error.code === 'Feature.Disabled'
            ) {
                setMessage?.(
                    'Password reset by email is not available right now.',
                )
            } else if (error instanceof ApiError && error.status === 429) {
                setMessage?.('Too many attempts. Wait a minute and try again.')
            } else {
                setMessage?.('Something went wrong. Try again.')
            }
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <div className={className}>
            {!requested ? (
                <Form onSubmit={handleSubmit(onForgotPassword)}>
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
                                    placeholder="Email or username"
                                    autoComplete="username"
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
                        {isSubmitting ? 'Sending...' : 'Send code'}
                    </Button>
                </Form>
            ) : (
                <>{children}</>
            )}
        </div>
    )
}

export default ForgotPasswordForm
