import { useState } from 'react'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import { apiCorrectEmail } from '@/infrastructure/api/accountApi'
import { ApiError } from '@/core'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { CommonProps } from '@/kit/types/common'

interface CorrectEmailFormProps extends CommonProps {
    setMessage?: (message: string) => void
    /** Called with the new address once the backend replaced it and sent a code there. */
    onDone: (email: string) => void
    onCancel: () => void
}

type CorrectEmailFormSchema = {
    newEmail: string
}

const validationSchema = z.object({
    newEmail: z.string().email({ message: 'Enter a valid email address' }),
})

function correctEmailMessage(error: unknown): string {
    if (error instanceof ApiError) {
        switch (error.code) {
            case 'User.EmailTaken':
                return 'That email address is already in use.'
            case 'Email.Unchanged':
                return 'That is already your email address. Use "Resend code" instead.'
            case 'Email.AlreadyVerified':
                return 'Your email is already verified.'
            case 'Email.TooManyCodes':
                return 'Too many codes were requested. Try again in an hour.'
            case 'Email.SendFailed':
                return 'Your address was changed, but we could not send the email right now. Use "Resend code" in a moment.'
            default:
                return error.message || 'Could not change the email. Try again.'
        }
    }
    return 'Could not change the email. Try again.'
}

/** "Wrong email?" — replaces a still-unverified address; the backend then sends a fresh code to it. */
const CorrectEmailForm = (props: CorrectEmailFormProps) => {
    const { className, setMessage, onDone, onCancel } = props
    const [isSubmitting, setSubmitting] = useState(false)

    const {
        handleSubmit,
        formState: { errors },
        control,
    } = useForm<CorrectEmailFormSchema>({
        resolver: zodResolver(validationSchema),
        defaultValues: { newEmail: '' },
    })

    const onSubmit = async (values: CorrectEmailFormSchema) => {
        setSubmitting(true)
        setMessage?.('')
        try {
            await apiCorrectEmail(values.newEmail.trim())
            onDone(values.newEmail.trim())
        } catch (error) {
            setMessage?.(correctEmailMessage(error))
        } finally {
            setSubmitting(false)
        }
    }

    return (
        <div className={className}>
            <Form onSubmit={handleSubmit(onSubmit)}>
                <FormItem
                    label="Your correct email address"
                    invalid={Boolean(errors.newEmail)}
                    errorMessage={errors.newEmail?.message}
                >
                    <Controller
                        name="newEmail"
                        control={control}
                        render={({ field }) => (
                            <Input
                                type="email"
                                placeholder="name@example.com"
                                autoComplete="email"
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
                    {isSubmitting ? 'Sending...' : 'Change email and send code'}
                </Button>
            </Form>
            <div className="mt-4 text-center">
                <Button
                    size="sm"
                    variant="plain"
                    type="button"
                    onClick={onCancel}
                >
                    Back to the code
                </Button>
            </div>
        </div>
    )
}

export default CorrectEmailForm
