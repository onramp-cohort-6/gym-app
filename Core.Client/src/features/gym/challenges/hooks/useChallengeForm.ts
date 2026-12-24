import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import dayjs from 'dayjs'
import { apiGetChallenge } from '@/infrastructure/api/gym/challengeApi'
import { formatTimestamp, parseTimestamp } from '@/infrastructure/api/gym/dates'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { uploadGymImage } from '@/utils/uploadGymImage'
import type { ChallengeDto } from '@/infrastructure/api/gym/challengeApi'
import type {
    ChallengeFields,
    ChallengeFormErrors,
    ChallengeFormProps,
    ChallengeFormState,
} from '../interfaces'

const EMPTY: ChallengeFields = {
    title: '',
    description: '',
    coverMediaAssetId: null,
    startsAt: '',
    endsAt: '',
    rewards: ['', '', ''],
}

const toInput = (value: string) =>
    dayjs(parseTimestamp(value)).format('YYYY-MM-DDTHH:mm')

const toFields = (challenge: ChallengeDto): ChallengeFields => {
    const bonus = (rank: number) =>
        String(
            challenge.rewards.find((r) => r.rank === rank)?.bonusPoints ?? '',
        )
    return {
        title: challenge.title,
        description: challenge.description,
        coverMediaAssetId: challenge.coverMediaAssetId,
        startsAt: toInput(challenge.startsAt),
        endsAt: toInput(challenge.endsAt),
        rewards: [bonus(1), bonus(2), bonus(3)],
    }
}

export default function useChallengeForm({
    item,
    onSubmit,
}: ChallengeFormProps): ChallengeFormState {
    const { t } = useTranslation()
    const [saved, setSaved] = useState<ChallengeDto | null>(null)
    const [fields, setFields] = useState<ChallengeFields>(EMPTY)
    const [errors, setErrors] = useState<ChallengeFormErrors>({})
    const [isLoading, setIsLoading] = useState(Boolean(item))
    const [loadFailed, setLoadFailed] = useState(false)
    const [isUploading, setIsUploading] = useState(false)
    const [coverName, setCoverName] = useState('')

    // The list row has no description, cover id or rewards, so editing reads the whole challenge first.
    useEffect(() => {
        if (!item) return
        let cancelled = false
        apiGetChallenge(item.id)
            .then((full) => {
                if (cancelled) return
                setSaved(full)
                setFields(toFields(full))
            })
            .catch(() => !cancelled && setLoadFailed(true))
            .finally(() => !cancelled && setIsLoading(false))
        return () => {
            cancelled = true
        }
    }, [item])

    const published = saved && saved.status !== 'Draft' ? saved : null

    const set: ChallengeFormState['set'] = (key, value) =>
        setFields((current) => ({ ...current, [key]: value }))

    const setReward = (index: number, value: string) =>
        setFields((current) => {
            const rewards: ChallengeFields['rewards'] = [...current.rewards]
            rewards[index] = value
            return { ...current, rewards }
        })

    const pickCover = async (file: File) => {
        setIsUploading(true)
        try {
            set('coverMediaAssetId', await uploadGymImage(file))
            setCoverName(file.name)
        } catch (error) {
            showApiErrorToast(error, t('gym.challenges.coverFailed'))
        } finally {
            setIsUploading(false)
        }
    }

    const save = () => {
        const found: ChallengeFormErrors = {}
        const required = t('gym.challenges.required')
        if (!fields.title.trim()) found.title = required
        if (!published) {
            if (!fields.startsAt) found.startsAt = required
            if (!fields.endsAt) found.endsAt = required
            else if (
                fields.startsAt &&
                new Date(fields.endsAt) <= new Date(fields.startsAt)
            ) {
                found.endsAt = t('gym.challenges.endAfterStart')
            }
            const rewards = fields.rewards.map((points) =>
                /^\d{1,6}$/.test(points) && Number(points) > 30
                    ? undefined
                    : t('gym.challenges.rewardRule'),
            )
            if (rewards.some(Boolean)) found.rewards = rewards
        }
        setErrors(found)
        if (Object.keys(found).length > 0) return

        void onSubmit({
            title: fields.title.trim(),
            description: fields.description.trim(),
            coverMediaAssetId: fields.coverMediaAssetId,
            // Locked values go back exactly as they came.
            startsAt:
                published?.startsAt ??
                formatTimestamp(new Date(fields.startsAt)),
            endsAt:
                published?.endsAt ?? formatTimestamp(new Date(fields.endsAt)),
            rewards:
                published?.rewards ??
                fields.rewards.map((points, index) => ({
                    rank: index + 1,
                    bonusPoints: Number(points),
                })),
        })
    }

    return {
        fields,
        errors,
        isLocked: published !== null,
        isLoading,
        loadFailed,
        isUploading,
        coverName,
        set,
        setReward,
        pickCover: (file) => void pickCover(file),
        save,
    }
}
