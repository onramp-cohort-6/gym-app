import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import type { TilesProps } from '../../interfaces'

const Tiles = ({ tiles }: TilesProps) => (
    <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
        {tiles.map((tile) => (
            <AdaptiveCard key={tile.key}>
                <p className="text-sm text-gray-500">{tile.label}</p>
                <h3 className="mt-1">{tile.value.toLocaleString('en')}</h3>
                {tile.note && (
                    <p className="mt-1 text-sm text-gray-500">{tile.note}</p>
                )}
            </AdaptiveCard>
        ))}
    </div>
)

export default Tiles
