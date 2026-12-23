import { TbMailPlus, TbUserPlus } from 'react-icons/tb'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import type { MethodChoiceSectionProps } from '../interfaces'

/**
 * Step one for people allowed to force add in Multi mode: invite by email (the person sets their own
 * password) or create the account directly (an admin sets the password). Presentational only.
 */
const MethodChoiceSection = ({
    canInviteByEmail,
    onChoose,
}: MethodChoiceSectionProps) => (
    <div className="grid gap-6 md:grid-cols-2">
        <button
            type="button"
            disabled={!canInviteByEmail}
            className="text-start disabled:cursor-not-allowed disabled:opacity-60"
            onClick={() => onChoose('invite')}
        >
            <AdaptiveCard className="h-full transition-shadow hover:shadow-md">
                <div className="flex flex-col gap-3 p-2">
                    <TbMailPlus className="text-3xl text-primary" />
                    <h5>Invite by email</h5>
                    <p className="text-sm text-gray-500">
                        We email an invite link. The person chooses their own
                        password and joins the workspace you pick. The safest
                        way to add someone.
                    </p>
                    {!canInviteByEmail && (
                        <p className="text-sm text-amber-600">
                            Not available: the email service is not active yet.
                        </p>
                    )}
                </div>
            </AdaptiveCard>
        </button>
        <button
            type="button"
            className="text-start"
            onClick={() => onChoose('force')}
        >
            <AdaptiveCard className="h-full transition-shadow hover:shadow-md">
                <div className="flex flex-col gap-3 p-2">
                    <TbUserPlus className="text-3xl text-primary" />
                    <h5>Add directly (force add)</h5>
                    <p className="text-sm text-gray-500">
                        Create the account right now with a password you set.
                        Use it when the person cannot receive email, or for
                        accounts you manage yourself.
                    </p>
                </div>
            </AdaptiveCard>
        </button>
    </div>
)

export default MethodChoiceSection
