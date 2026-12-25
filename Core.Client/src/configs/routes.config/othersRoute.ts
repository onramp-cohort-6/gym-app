import { lazy } from 'react'
import type { Routes } from '@/kit/types/routes'

const othersRoute: Routes = [
    {
        key: 'accessDenied',
        path: `/access-denied`,
        component: lazy(() => import('@/features/access-denied')),
        // Any signed-in user. A requirement here sends the guard's redirect back to this page, forever.
        authority: [],
        meta: {
            pageBackgroundType: 'plain',
            pageContainerType: 'contained',
        },
    },
]

export default othersRoute
