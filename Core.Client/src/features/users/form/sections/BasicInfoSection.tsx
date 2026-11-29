import { useFormContext } from 'react-hook-form'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Input from '@/kit/ui/Input'
import { FormItem } from '@/kit/ui/Form'
import { useTranslation } from 'react-i18next'
import type { UserEditFormValues } from '../UserForm'

type Props = {
    email: string
    /** The backend's `Username.*` failure shown under the field (taken/invalid/reserved). */
    usernameError?: string | null
}

const BasicInfoSection = ({ email, usernameError }: Props) => {
    const { t } = useTranslation()
    const {
        register,
        formState: { errors },
    } = useFormContext<UserEditFormValues>()

    return (
        <AdaptiveCard>
            <h5 className="mb-4">Personal Info</h5>
            <div className="flex flex-col gap-4">
                <FormItem label="Email">
                    <Input value={email} disabled />
                </FormItem>
                <FormItem
                    label="Full Name"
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
                <FormItem label="Phone Number">
                    <Input
                        {...register('phoneNumber')}
                        placeholder="+1-202-555-0101"
                    />
                </FormItem>
                <FormItem label="Date of Birth">
                    <Input
                        {...register('dateOfBirth')}
                        placeholder="DD/MM/YYYY"
                    />
                </FormItem>
            </div>
        </AdaptiveCard>
    )
}

export default BasicInfoSection
