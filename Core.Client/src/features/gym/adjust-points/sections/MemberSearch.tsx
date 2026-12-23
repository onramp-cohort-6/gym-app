import { useTranslation } from 'react-i18next'
import Avatar from '@/kit/ui/Avatar'
import Card from '@/kit/ui/Card'
import Input from '@/kit/ui/Input'
import type { MemberSearchProps } from '../interfaces'

const MemberSearch = ({ state }: MemberSearchProps) => {
    const { t } = useTranslation()

    return (
        <Card>
            <Input
                value={state.search}
                placeholder={t('gym.points.searchMember')}
                aria-label={t('gym.points.searchMember')}
                onChange={(event) => state.setSearch(event.target.value)}
            />
            {state.searchError && <p className="mt-3">{state.searchError}</p>}
            <ul className="mt-3">
                {state.matches.map((match) => (
                    <li key={match.userId}>
                        <button
                            type="button"
                            aria-pressed={state.member?.userId === match.userId}
                            className="flex w-full items-center gap-3 rounded-lg p-2 text-start hover:bg-gray-100 aria-pressed:bg-gray-100 dark:hover:bg-gray-700 dark:aria-pressed:bg-gray-700"
                            onClick={() => state.selectMember(match)}
                        >
                            <Avatar
                                shape="circle"
                                src={match.avatarUrl ?? undefined}
                            />
                            <span className="font-medium">
                                {match.displayName}
                            </span>
                            {match.memberNumber && (
                                <span dir="ltr" className="text-gray-500">
                                    {match.memberNumber}
                                </span>
                            )}
                        </button>
                    </li>
                ))}
            </ul>
        </Card>
    )
}

export default MemberSearch
