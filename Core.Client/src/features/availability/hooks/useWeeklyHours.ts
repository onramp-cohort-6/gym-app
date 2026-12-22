import {
    createElement,
    useCallback,
    useEffect,
    useMemo,
    useRef,
    useState,
} from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import {
    apiGetCoachAvailability,
    apiSetCoachAvailability,
} from '@/infrastructure/api/gym/coachApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type { AvailabilitySlotDto } from '@/infrastructure/api/gym/coachApi'
import type {
    HoursBlock,
    HoursBlockError,
    WeeklyHoursState,
} from '../interfaces'

let nextKey = 0
const toBlocks = (slots: AvailabilitySlotDto[]): HoursBlock[] =>
    [...slots]
        .sort((a, b) => a.startTime.localeCompare(b.startTime))
        .map((slot) => ({ ...slot, key: `block-${nextKey++}` }))

/** `HH:mm` strings compare correctly as text. Two blocks may touch (12:00 end, 12:00 start). */
function findErrors(blocks: HoursBlock[]): Record<string, HoursBlockError> {
    const errors: Record<string, HoursBlockError> = {}
    for (const block of blocks) {
        if (!block.startTime || !block.endTime) errors[block.key] = 'missing'
        else if (block.startTime >= block.endTime) errors[block.key] = 'order'
        else if (
            blocks.some(
                (other) =>
                    other.key !== block.key &&
                    other.dayOfWeek === block.dayOfWeek &&
                    block.startTime < other.endTime &&
                    other.startTime < block.endTime,
            )
        )
            errors[block.key] = 'overlap'
    }
    return errors
}

/** The weekly hours of one coach: load, edit locally, and save the whole week in one request. */
export default function useWeeklyHours(coachId: string): WeeklyHoursState {
    const { t } = useTranslation()
    const [blocks, setBlocks] = useState<HoursBlock[]>([])
    const [saved, setSaved] = useState<HoursBlock[]>([])
    const [isLoading, setIsLoading] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const [loadFailed, setLoadFailed] = useState(false)
    const [isDirty, setIsDirty] = useState(false)
    const [reloadToken, setReloadToken] = useState(0)
    // Only the newest load may write: a slow answer for the previous coach is dropped.
    const requestId = useRef(0)
    const saving = useRef(false)

    useEffect(() => {
        const id = ++requestId.current
        setBlocks([])
        setSaved([])
        setIsDirty(false)
        setLoadFailed(false)
        if (!coachId) return
        setIsLoading(true)
        apiGetCoachAvailability(coachId)
            .then((availability) => {
                if (id !== requestId.current) return
                const loaded = toBlocks(availability.weekly)
                setBlocks(loaded)
                setSaved(loaded)
            })
            .catch(() => {
                if (id === requestId.current) setLoadFailed(true)
            })
            .finally(() => {
                if (id === requestId.current) setIsLoading(false)
            })
    }, [coachId, reloadToken])

    const errors = useMemo(() => findErrors(blocks), [blocks])

    const edit = useCallback(
        (change: (current: HoursBlock[]) => HoursBlock[]) => {
            setBlocks(change)
            setIsDirty(true)
        },
        [],
    )

    const save = async () => {
        if (saving.current || Object.keys(errors).length > 0) return
        saving.current = true
        setIsSaving(true)
        try {
            const result = toBlocks(
                await apiSetCoachAvailability(
                    coachId,
                    blocks.map(({ dayOfWeek, startTime, endTime }) => ({
                        dayOfWeek,
                        startTime,
                        endTime,
                    })),
                ),
            )
            setBlocks(result)
            setSaved(result)
            setIsDirty(false)
            toast.push(
                createElement(Notification, {
                    title: t('availability.hoursSaved'),
                    type: 'success',
                }),
                { placement: 'top-center' },
            )
        } catch (error) {
            // The edits stay on screen, so nothing typed is lost.
            showApiErrorToast(error, t('availability.hoursSaveFailed'))
        } finally {
            saving.current = false
            setIsSaving(false)
        }
    }

    return {
        blocks,
        errors,
        isLoading,
        isSaving,
        loadFailed,
        isDirty,
        addBlock: (dayOfWeek) =>
            edit((current) => [
                ...current,
                {
                    key: `block-${nextKey++}`,
                    dayOfWeek,
                    startTime: '09:00',
                    endTime: '17:00',
                },
            ]),
        changeBlock: (key, patch) =>
            edit((current) =>
                current.map((block) =>
                    block.key === key ? { ...block, ...patch } : block,
                ),
            ),
        removeBlock: (key) =>
            edit((current) => current.filter((block) => block.key !== key)),
        save,
        discard: () => {
            setBlocks(saved)
            setIsDirty(false)
        },
        reload: () => setReloadToken((value) => value + 1),
    }
}
