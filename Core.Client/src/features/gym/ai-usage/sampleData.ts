import { daysBetween } from './dates'
import type { AiUsageItemDto } from '@/infrastructure/api/gym/aiUsageApi'

const FEATURES = ['Assistant', 'Buddy', 'Coach', 'Embedding'] as const

/**
 * Made-up usage rows for the range, shown with a "Demo data" badge while the route is flagged coming soon. The
 * numbers come from the day and feature only, so the page looks the same on every visit.
 */
export function sampleAiUsage(from: string, to: string): AiUsageItemDto[] {
    return daysBetween(from, to).flatMap((date, dayIndex) =>
        FEATURES.map((feature, featureIndex) => {
            const requests = 12 + ((dayIndex * 7 + featureIndex * 11) % 40)
            const promptTokens = requests * (380 + featureIndex * 90)
            const completionTokens = requests * (140 + featureIndex * 30)
            return {
                date,
                feature,
                requests,
                promptTokens,
                completionTokens,
                costUsd:
                    Math.round(
                        (promptTokens * 0.000003 +
                            completionTokens * 0.000015) *
                            10000,
                    ) / 10000,
            }
        }),
    )
}
