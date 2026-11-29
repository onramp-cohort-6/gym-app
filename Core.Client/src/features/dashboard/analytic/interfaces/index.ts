import type {
    Period,
    PeriodData,
    WebAnalyticData,
    DeviceSessionData,
    TopChannelData,
    TrafficEntry,
    TopPage,
    GetAnalyticDashboardResponse,
} from '@/domain/interfaces/IAnalyticDashboard'

export interface AnalyticDashboardState {
    data: GetAnalyticDashboardResponse | null
    loading: boolean
    selectedPeriod: Period
    setSelectedPeriod: (period: Period) => void
}

export interface AnalyticHeaderProps {
    selectedPeriod: Period
    onSelectedPeriodChange: (value: Period) => void
}

export interface WebAnalyticProps {
    data: WebAnalyticData
}

export interface MetricsProps {
    data: PeriodData['metrics']
    selectedPeriod: Period
}

export interface TopPerformingPagesProps {
    data: TopPage[]
}

export interface DeviceSessionProps {
    data: DeviceSessionData
}

export interface TopChannelProps {
    data: TopChannelData
}

export interface TrafficProps {
    data: TrafficEntry[]
}
