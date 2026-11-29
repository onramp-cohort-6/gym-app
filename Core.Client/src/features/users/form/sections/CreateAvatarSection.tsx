import { useFormContext, Controller } from 'react-hook-form'
import Input from '@/kit/ui/Input'
import { FormItem } from '@/kit/ui/Form'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import { isFeatureAvailable } from '@/configs/features.config'
import { ComingSoonBadge } from '@/components/ComingSoon'
import type { UserCreateFormValues } from '../UserCreateForm'

const CreateAvatarSection = () => {
    const { control } = useFormContext<UserCreateFormValues>()
    // A saved avatar URL renders a broken image until backend phase 1 — same
    // gate as the upload controls in AvatarSection / AvatarUpload.
    const photoAvailable = isFeatureAvailable('profilePhoto')

    return (
        <AdaptiveCard>
            <div className="flex items-center gap-2 mb-4">
                <h5 className="mb-0">Photo</h5>
                {!photoAvailable && <ComingSoonBadge feature="profilePhoto" />}
            </div>
            <FormItem label="Avatar URL">
                <Controller
                    name="avatarUrl"
                    control={control}
                    render={({ field }) => (
                        <Input
                            {...field}
                            disabled={!photoAvailable}
                            placeholder="https://example.com/avatar.jpg"
                        />
                    )}
                />
            </FormItem>
        </AdaptiveCard>
    )
}

export default CreateAvatarSection
