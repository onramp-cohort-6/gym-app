import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import FormItem from '@/kit/ui/Form/FormItem'
import FormContainer from '@/kit/ui/Form/FormContainer'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import PhoneNumbersFields from './PhoneNumbersFields'
import AddressesFields from './AddressesFields'
import AvatarUpload from './AvatarUpload'
import { BIRTHDAY_MIN, profileFormSchema, todayLocalIso } from './schema'
import { GENDER_OPTIONS } from '@/domain/constants/gender.constant'
import type { Gender } from '@/domain/constants/gender.constant'
import type { ProfileFormSchema } from './schema'
import type { ProfileSectionProps } from '../../interfaces'

const ProfileSection = ({
    profile,
    isSubmitting,
    onSubmit,
    avatarUrl,
    isAvatarUploading,
    onUploadAvatar,
    onDeleteAvatar,
}: ProfileSectionProps) => {
    const {
        control,
        handleSubmit,
        register,
        formState: { errors },
    } = useForm<ProfileFormSchema>({
        resolver: zodResolver(profileFormSchema),
        defaultValues: { gender: null },
        values: profile ?? undefined,
    })

    const submit = (values: ProfileFormSchema) =>
        onSubmit({
            firstName: values.firstName,
            lastName: values.lastName,
            email: values.email ?? '',
            username: values.username ?? '',
            birthday: values.birthday ?? '',
            gender: values.gender ?? null,
        })

    return (
        <div className="flex flex-col gap-4">
            <form onSubmit={handleSubmit(submit)}>
                <AdaptiveCard>
                    <h5 className="mb-6">Personal Info</h5>
                    <AvatarUpload
                        avatarUrl={avatarUrl}
                        isUploading={isAvatarUploading}
                        onUpload={onUploadAvatar}
                        onDelete={onDeleteAvatar}
                    />
                    <FormContainer>
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                            <FormItem
                                label="First Name"
                                invalid={!!errors.firstName}
                                errorMessage={errors.firstName?.message}
                            >
                                <Input
                                    {...register('firstName')}
                                    placeholder="First name"
                                />
                            </FormItem>
                            <FormItem
                                label="Last Name"
                                invalid={!!errors.lastName}
                                errorMessage={errors.lastName?.message}
                            >
                                <Input
                                    {...register('lastName')}
                                    placeholder="Last name"
                                />
                            </FormItem>
                        </div>
                        <FormItem label="Email">
                            <Input
                                {...register('email')}
                                disabled
                                placeholder="Email"
                                type="email"
                            />
                            <p className="text-xs text-gray-400 mt-1">
                                Change your email from the Security tab —
                                it&apos;s a separate, password-confirmed step.
                            </p>
                        </FormItem>
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                            <FormItem
                                label="Birthday"
                                invalid={!!errors.birthday}
                                errorMessage={errors.birthday?.message}
                            >
                                <Input
                                    {...register('birthday')}
                                    max={todayLocalIso()}
                                    min={BIRTHDAY_MIN}
                                    placeholder="YYYY-MM-DD"
                                    type="date"
                                />
                            </FormItem>
                            <FormItem label="Gender">
                                <Controller
                                    name="gender"
                                    control={control}
                                    render={({ field }) => (
                                        <Select<{
                                            value: Gender
                                            label: string
                                        }>
                                            isClearable
                                            options={GENDER_OPTIONS}
                                            value={
                                                GENDER_OPTIONS.find(
                                                    (o) =>
                                                        o.value === field.value,
                                                ) ?? null
                                            }
                                            onChange={(opt) =>
                                                field.onChange(
                                                    opt ? opt.value : null,
                                                )
                                            }
                                        />
                                    )}
                                />
                            </FormItem>
                        </div>
                    </FormContainer>
                    <div className="flex justify-end mt-4">
                        <Button
                            type="submit"
                            variant="solid"
                            loading={isSubmitting}
                        >
                            Save
                        </Button>
                    </div>
                </AdaptiveCard>
            </form>

            {/* Both are their own CRUD resources (GET/POST/PUT/DELETE
                /account/addresses and /account/phone-numbers) — each
                add/edit/delete saves immediately, no shared submit button
                needed for either. */}
            <AddressesFields />
            <PhoneNumbersFields />
        </div>
    )
}

export default ProfileSection
