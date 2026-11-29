import { useRef, useState } from 'react'
import Avatar from '@/kit/ui/Avatar'
import Button from '@/kit/ui/Button'
import { PiUserDuotone } from 'react-icons/pi'
import { isFeatureAvailable } from '@/configs/features.config'
import { ComingSoonBadge } from '@/components/ComingSoon'
import type { ChangeEvent } from 'react'

interface AvatarUploadProps {
    avatarUrl: string | null
    isUploading: boolean
    onUpload: (file: File) => Promise<void>
    onDelete: () => Promise<void>
}

const AvatarUpload = ({
    avatarUrl,
    isUploading,
    onUpload,
    onDelete,
}: AvatarUploadProps) => {
    const inputRef = useRef<HTMLInputElement>(null)
    const [error, setError] = useState<string | null>(null)
    // Uploads work but the stored URL 404s until backend phase 1 — the
    // controls stay visible, disabled + badged, so the roadmap shows.
    const photoAvailable = isFeatureAvailable('profilePhoto')

    const handleFileChange = async (e: ChangeEvent<HTMLInputElement>) => {
        const file = e.target.files?.[0]
        e.target.value = ''
        if (!file) return
        if (!file.type.startsWith('image/')) {
            setError('Only image files are allowed')
            return
        }
        setError(null)
        await onUpload(file)
    }

    return (
        <div className="flex items-center gap-4 mb-6">
            <Avatar
                size={64}
                {...(avatarUrl
                    ? { src: avatarUrl }
                    : { icon: <PiUserDuotone /> })}
            />
            <div>
                {error && <p className="text-error text-xs mb-1">{error}</p>}
                <div className="flex items-center gap-2">
                    <Button
                        type="button"
                        size="sm"
                        variant="default"
                        loading={isUploading}
                        disabled={!photoAvailable}
                        onClick={() => inputRef.current?.click()}
                    >
                        {avatarUrl ? 'Change photo' : 'Upload photo'}
                    </Button>
                    {avatarUrl && (
                        <Button
                            type="button"
                            size="sm"
                            variant="plain"
                            disabled={isUploading || !photoAvailable}
                            onClick={() => onDelete()}
                        >
                            Remove
                        </Button>
                    )}
                    {!photoAvailable && (
                        <ComingSoonBadge feature="profilePhoto" />
                    )}
                </div>
                <input
                    ref={inputRef}
                    type="file"
                    accept="image/*"
                    className="hidden"
                    onChange={handleFileChange}
                />
            </div>
        </div>
    )
}

export default AvatarUpload
