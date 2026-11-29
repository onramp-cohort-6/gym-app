import classNames from '@/kit/utils/classNames'
import type { CommonProps } from '@/kit/types/common'

/**
 * The backend's shared password-policy validator emits one field error per
 * broken rule, each prefixed with a stable code — e.g.
 * "Password.NoDigit: Password must contain at least one digit". The prefix is
 * stripped so the list reads as plain reasons; entries without a code prefix
 * pass through untouched.
 */
const RULE_CODE_PREFIX = /^[A-Za-z]+\.[A-Za-z]+:\s*/

const stripPasswordRuleCode = (message: string): string =>
    message.replace(RULE_CODE_PREFIX, '')

export interface PasswordRuleErrorsProps extends CommonProps {
    messages?: string[] | null
}

/**
 * Renders EVERY entry of a password field's 422 error array as a list under
 * the field — showing only the first would hide the other broken rules.
 * Render inside a FormItem, after the input.
 */
const PasswordRuleErrors = (props: PasswordRuleErrorsProps) => {
    const { messages, className } = props

    const items = (messages ?? [])
        .map(stripPasswordRuleCode)
        .map((message) => message.trim())
        .filter((message) => message.length > 0)

    if (items.length === 0) return null

    return (
        <ul
            className={classNames(
                'mt-1 text-error text-sm font-semibold list-disc list-inside',
                className,
            )}
        >
            {items.map((item) => (
                <li key={item}>{item}</li>
            ))}
        </ul>
    )
}

export default PasswordRuleErrors
