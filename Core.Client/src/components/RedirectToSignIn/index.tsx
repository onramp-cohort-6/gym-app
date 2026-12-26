import { Navigate } from 'react-router'

/** `/sign-up` no longer exists on the website (M1.20-D): an old link or bookmark goes to sign-in. */
const RedirectToSignIn = () => <Navigate replace to="/sign-in" />

export default RedirectToSignIn
