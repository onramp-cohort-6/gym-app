import { lazy } from 'react'
import { ADMIN, USER } from '@/domain/constants/roles.constant'
import type { Routes } from '@/kit/types/routes'

const othersRoute: Routes = [
    {
        key: 'accessDenied',
        path: `/access-denied`,
        component: lazy(() => import('@/features/access-denied')),
        authority: [ADMIN, USER],
        meta: {
            pageBackgroundType: 'plain',
            pageContainerType: 'contained',
        },
    },
]

export default othersRoute
