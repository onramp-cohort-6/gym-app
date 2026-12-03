import dayjs from 'dayjs'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Tag from '@/kit/ui/Tag'
import Table from '@/kit/ui/Table'
import type { BillingSectionProps } from '../../interfaces'

const { Tr, Th, Td, THead, TBody } = Table

const BillingSection = ({ settings }: BillingSectionProps) => {
    if (!settings) return null

    return (
        <div className="flex flex-col gap-4">
            <AdaptiveCard>
                <h5 className="mb-4">Current Plan</h5>
                <div className="flex flex-col gap-2">
                    <div className="flex items-center gap-2">
                        <span className="font-semibold text-lg">
                            {settings.currentPlan.plan}
                        </span>
                        <Tag className="bg-emerald-100 text-emerald-700">
                            {settings.currentPlan.status}
                        </Tag>
                    </div>
                    <p className="text-gray-500">
                        Billing cycle:{' '}
                        <span className="text-gray-700 font-medium">
                            {settings.currentPlan.billingCycle}
                        </span>
                    </p>
                    <p className="text-gray-500">
                        Next payment:{' '}
                        <span className="text-gray-700 font-medium">
                            {dayjs
                                .unix(settings.currentPlan.nextPaymentDate)
                                .format('D MMM YYYY')}
                        </span>
                    </p>
                    <p className="text-gray-500">
                        Amount:{' '}
                        <span className="text-gray-700 font-medium">
                            ${settings.currentPlan.amount.toFixed(2)}
                        </span>
                    </p>
                </div>
            </AdaptiveCard>

            <AdaptiveCard>
                <h5 className="mb-4">Payment Methods</h5>
                <div className="flex flex-col gap-3">
                    {settings.paymentMethods.map((pm) => (
                        <div
                            key={pm.cardId}
                            className="flex items-center justify-between p-3 border rounded-lg"
                        >
                            <div className="flex items-center gap-3">
                                <span className="font-bold text-sm">
                                    {pm.cardType}
                                </span>
                                <span>•••• {pm.last4Number}</span>
                                <span className="text-gray-500 text-sm">
                                    {pm.expMonth}/{pm.expYear}
                                </span>
                            </div>
                            {pm.primary && (
                                <Tag className="bg-blue-100 text-blue-700">
                                    Primary
                                </Tag>
                            )}
                        </div>
                    ))}
                </div>
            </AdaptiveCard>

            <AdaptiveCard>
                <h5 className="mb-4">Transaction History</h5>
                <Table>
                    <THead>
                        <Tr>
                            <Th>ID</Th>
                            <Th>Item</Th>
                            <Th>Status</Th>
                            <Th>Amount</Th>
                            <Th>Date</Th>
                        </Tr>
                    </THead>
                    <TBody>
                        {settings.transactionHistory.map((tx) => (
                            <Tr key={tx.id}>
                                <Td>{tx.id}</Td>
                                <Td>{tx.item}</Td>
                                <Td>
                                    <Tag
                                        className={
                                            tx.status === 'paid'
                                                ? 'bg-emerald-100 text-emerald-700'
                                                : 'bg-amber-100 text-amber-700'
                                        }
                                    >
                                        {tx.status}
                                    </Tag>
                                </Td>
                                <Td>${tx.amount.toFixed(2)}</Td>
                                <Td>
                                    {dayjs.unix(tx.date).format('D MMM YYYY')}
                                </Td>
                            </Tr>
                        ))}
                    </TBody>
                </Table>
            </AdaptiveCard>
        </div>
    )
}

export default BillingSection
