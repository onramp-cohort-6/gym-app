import { useState } from 'react'
import { useFormContext } from 'react-hook-form'
import Upload from '@/kit/ui/Upload'
import Avatar from '@/kit/ui/Avatar'
import Spinner from '@/kit/ui/Spinner'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import toast from '@/kit/ui/toast'
import Notification from '@/kit/ui/Notification'
import { apiUploadUserAvatar } from '@/infrastructure/api/userApi'
import { isFeatureAvailable } from '@/configs/features.config'
import { ComingSoonBadge } from '@/components/ComingSoon'
import type { UserEditFormValues } from '../UserForm'

interface AvatarSectionProps {
    userId: string
}

const AvatarSection = ({ userId }: AvatarSectionProps) => {
    const { watch, setValue } = useFormContext<UserEditFormValues>()
    const avatarUrl = watch('avatarUrl')
    const [uploading, setUploading] = useState(false)

    // Stored avatar URLs 404 until backend phase 1 — uploads stay disabled
    // and badged while the flag says so (see AvatarUpload for the same gate).
    const photoAvailable = isFeatureAvailable('profilePhoto')

    const handleFileChange = async (files: File[]) => {
        if (!files.length || !photoAvailable) return
        setUploading(true)
        try {
            const result = await apiUploadUserAvatar(userId, files[0])
            setValue('avatarUrl', result.data ?? undefined)
        } catch {
            toast.push(
                <Notification title="Failed to upload photo" type="danger" />,
                { placement: 'top-center' },
            )
        } finally {
            setUploading(false)
        }
    }

    return (
        <AdaptiveCard>
            <h5 className="mb-4">Photo</h5>
            <div className="flex flex-col items-center gap-3">
                <div className="relative">
                    <Avatar
                        size={80}
                        src={avatarUrl || undefined}
                        shape="circle"
                    />
                    {uploading && (
                        <div className="absolute inset-0 flex items-center justify-center rounded-full bg-black/30">
                            <Spinner size={24} />
                        </div>
                    )}
                </div>
                <div className="flex items-center gap-2">
                    <Upload
                        accept="image/*"
                        showList={false}
                        disabled={uploading || !photoAvailable}
                        onChange={handleFileChange}
                    >
                        <button
                            type="button"
                            className="text-sm text-primary"
                            disabled={uploading || !photoAvailable}
                        >
                            {uploading ? 'Uploading…' : 'Upload photo'}
                        </button>
                    </Upload>
                    {!photoAvailable && (
                        <ComingSoonBadge feature="profilePhoto" />
                    )}
                </div>
            </div>
        </AdaptiveCard>
    )
}

export default AvatarSection
