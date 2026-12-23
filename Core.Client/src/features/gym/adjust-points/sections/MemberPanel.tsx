import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Input from '@/kit/ui/Input'
import Spinner from '@/kit/ui/Spinner'
import { Form, FormItem } from '@/kit/ui/Form'
import { parseTimestamp } from '@/infrastructure/api/gym/dates'
import type { MemberPanelProps } from '../interfaces'

/** The picked member's points, the adjustment form and the history. */
const MemberPanel = ({ state }: MemberPanelProps) => {
    const { t } = useTranslation()
    const { member, points } = state

    if (!member) return null

    return (
        <Card>
            <h5>{member.displayName}</h5>
            {state.loadError && <p className="mt-3">{state.loadError}</p>}
            {!points && !state.loadError && <Spinner size={32} />}
            {points && (
                <>
                    <p className="mt-1 mb-4">
                        {t('gym.points.summary', {
                            balance: points.balance,
                            level: points.levelName,
                        })}
                    </p>
                    <Form
                        onSubmit={(event) => {
                            event.preventDefault()
                            state.ask()
                        }}
                    >
                        <FormItem label={t('gym.points.amount')}>
                            <Input
                                dir="ltr"
                                value={state.amount}
                                onChange={(e) =>
                                    state.setAmount(e.target.value)
                                }
                            />
                        </FormItem>
                        <FormItem label={t('gym.points.reason')}>
                            <Input
                                maxLength={200}
                                value={state.reason}
                                onChange={(e) =>
                                    state.setReason(e.target.value)
                                }
                            />
                        </FormItem>
                        {state.formError && (
                            <p role="alert" className="mb-3 text-error">
                                {state.formError}
                            </p>
                        )}
                        <Button type="submit" variant="solid">
                            {t('gym.points.adjust')}
                        </Button>
                    </Form>
                    <h6 className="mt-6 mb-2">{t('gym.points.history')}</h6>
                    {state.transactions.length === 0 && (
                        <p>{t('gym.points.noHistory')}</p>
                    )}
                    <ul>
                        {state.transactions.map((row) => (
                            <li
                                key={row.id}
                                className="flex justify-between gap-3 py-2"
                            >
                                <div>
                                    <p className="font-medium">{row.title}</p>
                                    <p className="text-sm text-gray-500">
                                        {parseTimestamp(
                                            row.occurredAt,
                                        ).toLocaleString()}
                                        {row.detail && ` · ${row.detail}`}
                                    </p>
                                </div>
                                <span dir="ltr" className="font-bold">
                                    {row.points > 0 && '+'}
                                    {row.points}
                                </span>
                            </li>
                        ))}
                    </ul>
                    {state.hasMore && (
                        <Button size="sm" onClick={state.loadMore}>
                            {t('gym.points.loadMore')}
                        </Button>
                    )}
                </>
            )}
        </Card>
    )
}

export default MemberPanel
