import { lazy } from 'react'
import type { Routes } from '@/kit/types/routes'

// Kept apart from authRoute, so the page is not framed by the sign-in layout.
const downloadRoute: Routes = [
    {
        key: 'download',
        path: `/download`,
        component: lazy(() => import('@/features/download')),
        authority: [],
    },
]

export default downloadRoute
