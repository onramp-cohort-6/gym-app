import { useMemo } from 'react'
import isEmpty from 'lodash/isEmpty'

function useAuthority(
    userAuthority: string[] = [],
    authority: string[] = [],
    emptyCheck = false,
) {
    const roleMatched = useMemo(() => {
        return authority.some((role) => userAuthority.includes(role))
    }, [authority, userAuthority])

    // Public item — no required permissions, visible to everyone.
    if (isEmpty(authority) || typeof authority === 'undefined') {
        return !emptyCheck
    }

    // Fail closed: a protected item needs a real permission match, so an
    // empty userAuthority can never satisfy a non-empty requirement.
    if (isEmpty(userAuthority)) {
        return false
    }

    return roleMatched
}

export default useAuthority
