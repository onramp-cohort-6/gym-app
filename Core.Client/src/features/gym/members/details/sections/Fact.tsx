import type { FactProps } from '../interfaces'

/** One label and value, inside a `dl`. */
const Fact = ({ label, value }: FactProps) => (
    <div>
        <dt className="text-sm text-gray-500 dark:text-gray-400">{label}</dt>
        <dd className="font-semibold heading-text">{value}</dd>
    </div>
)

export default Fact
