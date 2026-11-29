import { useCallback, useEffect, useRef, useState } from 'react'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type { FeatureSwitchItem } from '@/infrastructure/api/featureSwitchApi'
import type {
    FeatureSwitchesState,
    UseFeatureSwitchesOptions,
} from './interfaces'

/** Loads a feature switch list and saves one switch at a time; the list is re-read after every change. */
const useFeatureSwitches = ({
    load,
    save,
    active,
    onChanged,
}: UseFeatureSwitchesOptions): FeatureSwitchesState => {
    const [items, setItems] = useState<FeatureSwitchItem[]>([])
    const [isLoading, setLoading] = useState(false)
    const [savingKey, setSavingKey] = useState<string | null>(null)
    const loadRef = useRef(load)
    loadRef.current = load

    const reload = useCallback(async () => {
        setLoading(true)
        try {
            const res = await loadRef.current()
            setItems(res.data ?? [])
        } catch (error) {
            showApiErrorToast(error, 'Unable to load the features')
        } finally {
            setLoading(false)
        }
    }, [])

    useEffect(() => {
        if (active) void reload()
        else setItems([])
    }, [active, reload])

    const toggle = useCallback(
        async (key: string, enabled: boolean) => {
            setSavingKey(key)
            try {
                await save(key, enabled)
                await reload()
                onChanged?.()
            } catch (error) {
                showApiErrorToast(error, 'Unable to change the feature')
            } finally {
                setSavingKey(null)
            }
        },
        [save, reload, onChanged],
    )

    return { items, isLoading, savingKey, toggle, reload }
}

export default useFeatureSwitches
