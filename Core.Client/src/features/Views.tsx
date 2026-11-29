import { Suspense } from 'react'
import Loading from '@/kit/shared/Loading'
import AllRoutes from '@/routing/AllRoutes'
import { useLocation } from 'react-router'
import type { LayoutType } from '@/kit/types/theme'

interface ViewsProps {
    pageContainerType?: 'default' | 'gutterless' | 'contained'
    layout?: LayoutType
}

const Views = (props: ViewsProps) => {
    const location = useLocation()

    return (
        <Suspense
            key={location.key}
            fallback={<Loading loading={true} className="w-full" />}
        >
            <AllRoutes {...props} />
        </Suspense>
    )
}

export default Views
