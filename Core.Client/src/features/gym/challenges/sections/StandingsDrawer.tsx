import { useTranslation } from 'react-i18next'
import Button from '@/kit/ui/Button'
import Drawer from '@/kit/ui/Drawer'
import Spinner from '@/kit/ui/Spinner'
import Table from '@/kit/ui/Table'
import type { StandingsDrawerProps } from '../interfaces'

const { THead, TBody, Tr, Th, Td } = Table

const StandingsDrawer = ({ standings }: StandingsDrawerProps) => {
    const { t } = useTranslation()
    const { challenge, rows, isLoading, loadFailed, hasMore } = standings

    return (
        <Drawer
            isOpen={standings.isOpen}
            width={480}
            title={t('gym.challenges.standings')}
            onClose={standings.close}
            onRequestClose={standings.close}
        >
            <h5 className="mb-1">{challenge?.title}</h5>
            <p className="mb-4">{t('gym.challenges.standingsNote')}</p>
            {rows.length > 0 && (
                <Table>
                    <THead>
                        <Tr>
                            <Th>{t('gym.challenges.rank')}</Th>
                            <Th>{t('gym.challenges.member')}</Th>
                            <Th>{t('gym.challenges.checkIns')}</Th>
                        </Tr>
                    </THead>
                    <TBody>
                        {rows.map((row) => (
                            <Tr key={row.member.userId}>
                                <Td>{row.rank}</Td>
                                <Td>{row.member.displayName}</Td>
                                <Td>{row.checkIns}</Td>
                            </Tr>
                        ))}
                    </TBody>
                </Table>
            )}
            {isLoading && <Spinner className="mt-4" size={32} />}
            {loadFailed && (
                <p role="alert" className="mt-4 text-error">
                    {t('gym.challenges.loadFailed')}
                </p>
            )}
            {!isLoading && !loadFailed && rows.length === 0 && (
                <p>{t('gym.challenges.noStandings')}</p>
            )}
            {!isLoading && (hasMore || loadFailed) && (
                <Button className="mt-4" size="sm" onClick={standings.loadMore}>
                    {t(
                        loadFailed
                            ? 'gym.challenges.retry'
                            : 'gym.challenges.loadMore',
                    )}
                </Button>
            )}
        </Drawer>
    )
}

export default StandingsDrawer
