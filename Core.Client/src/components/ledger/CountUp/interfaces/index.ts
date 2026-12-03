export interface CountUpProps {
    value: number
    format: (value: number) => string
    durationMs?: number
    className?: string
}
