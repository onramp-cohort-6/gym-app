import { useState } from 'react'
import Input from '@/kit/ui/Input'
import Button from '@/kit/ui/Button'
import { FormItem, Form } from '@/kit/ui/Form'
import PasswordInput from '@/kit/shared/PasswordInput'
import classNames from '@/kit/utils/classNames'
import { useAuth } from '@/auth'
import useAppSettings from '@/hooks/useAppSettings'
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
    // Email, username OR phone number — the backend decides what it is (an `@`
    // means email, a leading `+` or `00` a phone number, anything else a
    // username). The only local check: a `+` number must look like a phone
    // number, so a typo is caught before the request.
    identifier: z
        .string()
        .min(1, {
            error: () => i18n.t('signIn.identifierRequired'),
        })
        .refine(
            (value) =>
                !value.trim().startsWith('+') ||
                /^\+[\d\s().-]{7,30}$/.test(value.trim()),
            { error: () => i18n.t('signIn.phoneInvalid') },
        ),
    password: z
        .string()
        .min(1, { error: () => i18n.t('signIn.passwordRequired') }),
})

const SignInForm = (props: SignInFormProps) => {
    const [isSubmitting, setSubmitting] = useState<boolean>(false)

    const { disableSubmit = false, className, setMessage, passwordHint } = props
    const { t } = useTranslation()
    // Public settings (already fetched by the sign-in page): the phone wording shows only while it works.
    const { phoneLogin } = useAppSettings()
    const identifierLabel = phoneLogin
        ? t('signIn.identifierWithPhone')
        : t('signIn.identifier')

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
                    label={identifierLabel}
                    invalid={Boolean(errors.identifier)}
                    errorMessage={errors.identifier?.message}
                >
                    <Controller
                        name="identifier"
                        control={control}
                        render={({ field }) => (
                            <Input
                                type="text"
                                placeholder={identifierLabel}
                                autoComplete="off"
                                {...field}
                            />
                        )}
                    />
                    {phoneLogin && (
                        <p className="mt-1 text-xs text-gray-500">
                            {t('signIn.phoneHint')}
                        </p>
                    )}
                </FormItem>
                <FormItem
                    label={t('signIn.password')}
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
                                placeholder={t('signIn.password')}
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
                    {t(isSubmitting ? 'signIn.submitting' : 'signIn.submit')}
                </Button>
            </Form>
        </div>
    )
}

export default SignInForm
