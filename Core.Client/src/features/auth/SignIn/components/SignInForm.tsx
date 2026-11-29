import { useState } from 'react'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import PasswordInput from '@/kit/shared/PasswordInput'
import classNames from '@/kit/utils/classNames'
import { useAuth } from '@/auth'
import i18n from '@/locales'
import { useTranslation } from 'react-i18next'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import type { CommonProps } from '@/kit/types/common'
import type { ReactNode } from 'react'

interface SignInFormProps extends CommonProps {
    disableSubmit?: boolean
    passwordHint?: string | ReactNode
    setMessage?: (message: string) => void
}

type SignInFormSchema = {
    identifier: string
    password: string
}

const validationSchema = z.object({
    // Email OR username — non-empty only, the backend decides what it is
    // (an `@` means email, anything else a username).
    identifier: z.string().min(1, {
        error: () => i18n.t('signIn.identifierRequired'),
    }),
    password: z.string().min(1, { message: 'Please enter your password' }),
})

const SignInForm = (props: SignInFormProps) => {
    const [isSubmitting, setSubmitting] = useState<boolean>(false)

    const { disableSubmit = false, className, setMessage, passwordHint } = props
    const { t } = useTranslation()

    const {
        handleSubmit,
        formState: { errors },
        control,
        resetField,
    } = useForm<SignInFormSchema>({
        defaultValues: {
            identifier: '',
            password: '',
        },
        resolver: zodResolver(validationSchema),
    })

    const { signIn } = useAuth()

    const onSignIn = async (values: SignInFormSchema) => {
        const { identifier, password } = values

        if (!disableSubmit) {
            setSubmitting(true)

            const result = await signIn({ identifier, password })

            if (result?.status === 'failed') {
                setMessage?.(result.message)
                // Keep the identifier, clear only the password.
                resetField('password')
            }
        }

        setSubmitting(false)
    }

    return (
        <div className={className}>
            <Form onSubmit={handleSubmit(onSignIn)}>
                <FormItem
                    label={t('signIn.identifier')}
                    invalid={Boolean(errors.identifier)}
                    errorMessage={errors.identifier?.message}
                >
                    <Controller
                        name="identifier"
                        control={control}
                        render={({ field }) => (
                            <Input
                                type="text"
                                placeholder={t('signIn.identifier')}
                                autoComplete="off"
                                {...field}
                            />
                        )}
                    />
                </FormItem>
                <FormItem
                    label="Password"
                    invalid={Boolean(errors.password)}
                    errorMessage={errors.password?.message}
                    className={classNames(
                        passwordHint ? 'mb-0' : '',
                        errors.password?.message ? 'mb-8' : '',
                    )}
                >
                    <Controller
                        name="password"
                        control={control}
                        rules={{ required: true }}
                        render={({ field }) => (
                            <PasswordInput
                                type="text"
                                placeholder="Password"
                                autoComplete="off"
                                {...field}
                            />
                        )}
                    />
                </FormItem>
                {passwordHint}
                <Button
                    block
                    loading={isSubmitting}
                    variant="solid"
                    type="submit"
                >
                    {isSubmitting ? 'Signing in...' : 'Sign In'}
                </Button>
            </Form>
        </div>
    )
}

export default SignInForm
