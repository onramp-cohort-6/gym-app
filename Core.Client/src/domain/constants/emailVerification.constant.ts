/**
 * Browser event fired by the HTTP layer when ANY call is refused with 403
 * `Auth.EmailVerificationRequired` (the S9 sign-in gate). The policy hook listens and
 * revalidates `GET /me/policy`, whose `mustVerifyEmail` then routes the user to /verify-email.
 */
export const EMAIL_VERIFICATION_REQUIRED_EVENT =
    'app:email-verification-required'

export const EMAIL_VERIFICATION_REQUIRED_CODE = 'Auth.EmailVerificationRequired'
