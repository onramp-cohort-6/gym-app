import { useFormContext } from 'react-hook-form'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Input from '@/kit/ui/Input'
import PasswordRuleErrors from '@/kit/shared/PasswordRuleErrors'
import { FormItem } from '@/kit/ui/Form'
import { useTranslation } from 'react-i18next'
import type { UserCreateFormValues } from '../UserCreateForm'
import { PASSWORD_MIN_LENGTH } from '@/configs/passwordPolicy'

type Props = {
    passwordRuleErrors?: string[]
    /** The backend's `Username.*` failure shown under the field (taken/invalid/reserved). */
    usernameError?: string | null
}

const CreateInfoSection = ({ passwordRuleErrors, usernameError }: Props) => {
    const { t } = useTranslation()
    const {
        register,
        formState: { errors },
    } = useFormContext<UserCreateFormValues>()

    return (
        <AdaptiveCard>
            <h5 className="mb-5">Basic Info</h5>
            <div className="flex flex-col gap-5">
                <FormItem
                    label="Email"
                    invalid={!!errors.email}
                    errorMessage={errors.email?.message}
                >
                    <Input
                        {...register('email')}
                        type="email"
                        placeholder="user@example.com"
                    />
                </FormItem>
                <FormItem
                    label="Password"
                    invalid={
                        !!errors.password ||
                        (passwordRuleErrors?.length ?? 0) > 0
                    }
                    errorMessage={errors.password?.message}
                >
                    <Input
                        {...register('password')}
                        type="password"
                        placeholder={`Min ${PASSWORD_MIN_LENGTH} characters`}
                    />
                    <PasswordRuleErrors messages={passwordRuleErrors} />
                </FormItem>
                <FormItem
                    label="Display Name"
                    invalid={!!errors.displayName}
                    errorMessage={errors.displayName?.message}
                >
                    <Input
                        {...register('displayName')}
                        placeholder="Full name"
                    />
                </FormItem>
                <FormItem
                    label={t('username.label')}
                    invalid={!!errors.username || !!usernameError}
                    errorMessage={
                        errors.username?.message ?? usernameError ?? undefined
                    }
                >
                    <Input
                        {...register('username')}
                        placeholder={t('username.label')}
                    />
                    <p className="text-xs text-gray-400 mt-1">
                        {t('username.hint')}
                    </p>
                </FormItem>
            </div>
        </AdaptiveCard>
    )
}

export default CreateInfoSection
