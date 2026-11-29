import Button from '@/kit/ui/Button'
import Card from '@/kit/ui/Card'
import Table from '@/kit/ui/Table'
import GrowShrinkValue from '@/kit/shared/GrowShrinkValue'
import { CSVLink } from 'react-csv'
import type { TopPerformingPagesProps } from '../../interfaces'

const { Tr, Td, TBody, THead, Th } = Table

const TopPerformingPages = ({ data }: TopPerformingPagesProps) => {
    return (
        <Card>
            <div className="flex items-center justify-between">
                <h4>Top pages</h4>
                <CSVLink
                    filename="top-page.csv"
                    data={data.map((row) => ({
                        pageUrl: row.pageUrl,
                        views: row.views.amount,
                        'View growth': `${row.views.growth}%`,
                        'Unique visitors': row.uniqueVisitor.amount,
                        'Unique visitors growth': `${row.uniqueVisitor.growth}%`,
                    }))}
                >
                    <Button size="sm">Export data</Button>
                </CSVLink>
            </div>
            <div className="mt-6">
                <Table hoverable={false}>
                    <THead>
                        <Tr>
                            <Th className="px-0!">Page url</Th>
                            <Th className="text-right! max-w-[100px]">Views</Th>
                            <Th className="px-0! text-right! max-w-[100px]">
                                Unique visitors
                            </Th>
                        </Tr>
                    </THead>
                    <TBody>
                        {data.map((row) => (
                            <Tr key={row.pageUrl}>
                                <Td className="px-0!">
                                    <div className="heading-text font-bold">
                                        {row.pageUrl}
                                    </div>
                                </Td>
                                <Td>
                                    <div className="flex items-center justify-end gap-2">
                                        <span>{row.views.amount}</span>
                                        <GrowShrinkValue
                                            className="font-bold"
                                            value={row.views.growth}
                                            suffix="%"
                                            positiveIcon="+"
                                            negativeIcon=""
                                        />
                                    </div>
                                </Td>
                                <Td className="px-0!">
                                    <div className="flex items-center justify-end gap-2">
                                        <span>{row.uniqueVisitor.amount}</span>
                                        <GrowShrinkValue
                                            className="font-bold"
                                            value={row.uniqueVisitor.growth}
                                            suffix="%"
                                            positiveIcon="+"
                                            negativeIcon=""
                                        />
                                    </div>
                                </Td>
                            </Tr>
                        ))}
                    </TBody>
                </Table>
            </div>
        </Card>
    )
}

export default TopPerformingPages
