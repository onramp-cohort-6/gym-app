import { createElement, useCallback, useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { ForbiddenError, NotImplementedError } from '@/core'
import { Notification, toast } from '@/kit/ui'
import {
    apiGetDirectoryOptions,
    apiGetGymListing,
    apiUpdateGymListing,
} from '@/infrastructure/api/gym/directoryApi'
import type { DirectoryOptionsDto } from '@/infrastructure/api/gym/directoryApi'
import { apiGetMyWorkspaceSettings } from '@/infrastructure/api/workspaceApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import { listingSchema, toFormValues, toRequest } from './schema'
import type {
    DirectoryListingState,
    ListingFormValues,
    ListingReadOnly,
    ListingStatus,
} from '../interfaces'

const statusOf = (error: unknown): ListingStatus => {
    if (error instanceof ForbiddenError) return 'forbidden'
    if (error instanceof NotImplementedError) return 'unavailable'
    return 'error'
}

export default function useDirectoryListing(): DirectoryListingState {
    const { t } = useTranslation()
    const [status, setStatus] = useState<ListingStatus>('loading')
    const [workspaceId, setWorkspaceId] = useState('')
    const [options, setOptions] = useState<DirectoryOptionsDto>({
        cities: [],
        amenities: [],
    })
    const [info, setInfo] = useState<ListingReadOnly>({
        name: '',
        logoUrl: null,
        phone: null,
    })
    const [isSaving, setIsSaving] = useState(false)
    const [version, setVersion] = useState(0)
    const resolver = useMemo(() => zodResolver(listingSchema(t)), [t])
    const form = useForm<ListingFormValues>({ resolver })
    const { reset, handleSubmit } = form

    useEffect(() => {
        let cancelled = false
        const load = async () => {
            setStatus('loading')
            try {
                // Read first: it refuses anyone who is not a gym admin.
                const listing = await apiGetGymListing()
                const [workspace, lists] = await Promise.all([
                    apiGetMyWorkspaceSettings(),
                    apiGetDirectoryOptions(),
                ])
                if (cancelled) return
                setWorkspaceId(workspace.data?.workspaceId ?? '')
                setOptions(lists)
                setInfo(listing)
                reset(toFormValues(listing))
                setStatus('ready')
            } catch (error) {
                if (!cancelled) setStatus(statusOf(error))
            }
        }
        void load()
        return () => {
            cancelled = true
        }
    }, [version, reset])

    const reload = useCallback(() => setVersion((v) => v + 1), [])

    const refreshInfo = useCallback(() => {
        apiGetGymListing()
            .then(setInfo)
            .catch((error) =>
                showApiErrorToast(error, t('gym.listing.loadFailed')),
            )
    }, [t])

    const save = handleSubmit(async (values) => {
        setIsSaving(true)
        try {
            const saved = await apiUpdateGymListing(toRequest(values))
            setInfo(saved)
            reset(toFormValues(saved))
            toast.push(
                createElement(Notification, {
                    title: t('gym.listing.saved'),
                    type: 'success',
                }),
                { placement: 'top-center' },
            )
        } catch (error) {
            showApiErrorToast(error, t('gym.listing.saveFailed'))
        } finally {
            setIsSaving(false)
        }
    })

    return {
        status,
        workspaceId,
        form,
        options,
        info,
        isSaving,
        reload,
        refreshInfo,
        save: () => void save(),
    }
}
