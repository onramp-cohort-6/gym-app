import { useCountUp } from './hooks'
import type { CountUpProps } from './interfaces'

export type { CountUpProps } from './interfaces'

export default function CountUp(props: CountUpProps) {
    const { value, format, durationMs, className } = props
    const shown = useCountUp(value, durationMs)
    return <span className={className}>{format(shown)}</span>
}
