import Button from '@/kit/ui/Button'
import type { NoAccessMessageProps } from '../../interfaces'

const NoAccessMessage = ({ onSignInAgain }: NoAccessMessageProps) => (
    <div className="text-center">
        <h2 className="mb-2">No access</h2>
        <p className="font-semibold heading-text mb-6">
            This dashboard is for gym staff. Please use the mobile app.
        </p>
        <Button variant="solid" onClick={onSignInAgain}>
            Sign in with a different account
        </Button>
    </div>
)

export default NoAccessMessage
