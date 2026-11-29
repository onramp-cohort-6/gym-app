export type Period = 'thisMonth' | 'thisWeek' | 'thisYear'

export interface AnalyticMetric {
    value: number
    growShrink: number
}

export interface WebAnalyticData {
    pageView: AnalyticMetric
    avgTimeOnPage: { value: string; growShrink: number }
    series: { name: string; data: number[] }[]
    date: string[]
}

export interface TopPage {
    pageUrl: string
    views: { amount: number; growth: number }
    uniqueVisitor: { amount: number; growth: number }
}

export interface DeviceSessionData {
    labels: string[]
    series: number[]
    percentage: number[]
}

export interface TopChannelEntry {
    id: string
    name: string
    img: string
    total: number
    percentage: number
}

export interface TopChannelData {
    visitors: number
    channels: TopChannelEntry[]
}

export interface TrafficEntry {
    source: string
    visits: number
    uniqueVisitors: number
    bounceRate: string
    avgSessionDuration: string
    progress: number
}

export interface PeriodData {
    metrics: {
        visitors: AnalyticMetric
        conversionRate: AnalyticMetric
        adCampaignClicks: AnalyticMetric
    }
    webAnalytic: WebAnalyticData
    traffic: TrafficEntry[]
    topChannel: TopChannelData
    deviceSession: DeviceSessionData
    topPages: TopPage[]
}

export interface GetAnalyticDashboardResponse {
    thisMonth: PeriodData
    thisWeek: PeriodData
    thisYear: PeriodData
}
