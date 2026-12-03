import type { Variants } from 'framer-motion'

export const columnsClass: Record<3 | 4 | 5, string> = {
    3: 'xl:grid-cols-3',
    4: 'xl:grid-cols-4',
    5: 'xl:grid-cols-5',
}

export const rowVariants: Variants = {
    hidden: {},
    show: { transition: { staggerChildren: 0.05 } },
}

export const itemVariants: Variants = {
    hidden: { opacity: 0, y: 8 },
    show: { opacity: 1, y: 0, transition: { duration: 0.25 } },
}
