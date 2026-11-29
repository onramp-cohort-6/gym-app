import InfoTip from '@/components/InfoTip'
import Skeleton from '@/kit/ui/Skeleton'
import Switcher from '@/kit/ui/Switcher'
import type { FeatureSwitchListProps } from './interfaces'

/** Feature switches grouped by their registry group, one on/off switch per feature. */
const FeatureSwitchList = ({
    items,
    isLoading,
    savingKey,
    onToggle,
    unavailableNote,
    describe,
}: FeatureSwitchListProps) => {
    if (isLoading && items.length === 0) {
        return (
            <div className="flex flex-col gap-2">
                <Skeleton height={44} className="rounded-lg" />
                <Skeleton height={44} className="rounded-lg" />
                <Skeleton height={44} className="rounded-lg" />
            </div>
        )
    }

    const groups = items.reduce<Map<string, typeof items>>((acc, item) => {
        acc.set(item.group, [...(acc.get(item.group) ?? []), item])
        return acc
    }, new Map())

    return (
        <div className="flex flex-col gap-5">
            {[...groups.entries()].map(([group, features]) => (
                <div key={group}>
                    <div className="mb-2 text-xs font-semibold uppercase tracking-wide text-gray-500 dark:text-gray-400">
                        {group}
                    </div>
                    <ul className="divide-y divide-gray-100 rounded-lg border dark:divide-gray-700">
                        {features.map((feature) => (
                            <li
                                key={feature.key}
                                className="flex items-center justify-between gap-3 px-3 py-2.5"
                            >
                                <div className="min-w-0">
                                    <div className="flex items-center gap-1.5 text-sm font-medium">
                                        <span className="truncate">
                                            {feature.title}
                                        </span>
                                        {describe?.(feature.key) && (
                                            <InfoTip
                                                {...describe(feature.key)!}
                                                label={`About ${feature.title}`}
                                            />
                                        )}
                                    </div>
                                    {!feature.available && (
                                        <div className="text-xs text-amber-600 dark:text-amber-400">
                                            {unavailableNote}
                                        </div>
                                    )}
                                </div>
                                <Switcher
                                    checked={
                                        feature.enabled && feature.available
                                    }
                                    disabled={
                                        !feature.available || savingKey !== null
                                    }
                                    isLoading={savingKey === feature.key}
                                    onChange={(_, e) =>
                                        // Switcher reports the OLD value; read the new one from the event.
                                        onToggle(feature.key, e.target.checked)
                                    }
                                />
                            </li>
                        ))}
                    </ul>
                </div>
            ))}
        </div>
    )
}

export default FeatureSwitchList
