import { useState } from 'react'
import type {
    GetAnalyticDashboardResponse,
    Period,
} from '@/domain/interfaces/IAnalyticDashboard'
import type { AnalyticDashboardState } from '../interfaces'

const ANALYTIC_DATA: GetAnalyticDashboardResponse = {
    thisMonth: {
        metrics: {
            visitors: { value: 149328, growShrink: 5.2 },
            conversionRate: { value: 6.8, growShrink: -1.8 },
            adCampaignClicks: { value: 17333, growShrink: 2.3 },
        },
        webAnalytic: {
            pageView: { value: 32124, growShrink: 4.2 },
            avgTimeOnPage: { value: '3m 16s', growShrink: -0.2 },
            series: [
                {
                    name: 'Natural',
                    data: [
                        45756, 52543, 38853, 24234, 33654, 26654, 21872, 20124,
                        65431, 84255, 15354, 10023,
                    ],
                },
                {
                    name: 'Referral',
                    data: [
                        35434, 41654, 62396, 42352, 13146, 18653, 29543, 37867,
                        36810, 51491, 32257, 35542,
                    ],
                },
                {
                    name: 'Direct',
                    data: [
                        87122, 57872, 74768, 99322, 75147, 38764, 62533, 47234,
                        82741, 56325, 45781, 47582,
                    ],
                },
            ],
            date: [
                '01 Jun',
                '02 Jun',
                '03 Jun',
                '04 Jun',
                '05 Jun',
                '06 Jun',
                '07 Jun',
                '08 Jun',
                '09 Jun',
                '10 Jun',
                '11 Jun',
                '12 Jun',
            ],
        },
        traffic: [
            {
                source: 'Direct',
                visits: 1500,
                uniqueVisitors: 1200,
                bounceRate: '40%',
                avgSessionDuration: '00:03:45',
                progress: 60,
            },
            {
                source: 'Natural',
                visits: 3000,
                uniqueVisitors: 2500,
                bounceRate: '35%',
                avgSessionDuration: '00:04:20',
                progress: 75,
            },
            {
                source: 'Referral',
                visits: 1000,
                uniqueVisitors: 850,
                bounceRate: '45%',
                avgSessionDuration: '00:03:10',
                progress: 80,
            },
            {
                source: 'Social Media',
                visits: 2000,
                uniqueVisitors: 1800,
                bounceRate: '50%',
                avgSessionDuration: '00:02:50',
                progress: 40,
            },
            {
                source: 'Email Campaign',
                visits: 800,
                uniqueVisitors: 700,
                bounceRate: '30%',
                avgSessionDuration: '00:05:00',
                progress: 55,
            },
        ],
        topChannel: {
            visitors: 79328,
            channels: [
                {
                    id: 'google',
                    name: 'Google',
                    img: '/img/others/google.png',
                    total: 31731,
                    percentage: 40,
                },
                {
                    id: 'instagram',
                    name: 'Instagram',
                    img: '/img/thumbs/instagram.png',
                    total: 23798,
                    percentage: 30,
                },
                {
                    id: 'facebook',
                    name: 'Facebook',
                    img: '/img/thumbs/facebook.png',
                    total: 11899,
                    percentage: 15,
                },
                {
                    id: 'x',
                    name: 'X',
                    img: '/img/thumbs/x.png',
                    total: 10313,
                    percentage: 13,
                },
            ],
        },
        deviceSession: {
            labels: ['Desktop', 'Mobile', 'Tablet'],
            series: [35103, 24633, 14441],
            percentage: [42.1, 33.7, 19.6],
        },
        topPages: [
            {
                pageUrl: '/dashboard',
                views: { amount: 6465, growth: 1.7 },
                uniqueVisitor: { amount: 1078, growth: 1.2 },
            },
            {
                pageUrl: '/affiliate',
                views: { amount: 3687, growth: 1.4 },
                uniqueVisitor: { amount: 801, growth: 0.9 },
            },
            {
                pageUrl: '/contract',
                views: { amount: 2918, growth: 2.6 },
                uniqueVisitor: { amount: 655, growth: 1.4 },
            },
            {
                pageUrl: '/products',
                views: { amount: 4882, growth: -0.7 },
                uniqueVisitor: { amount: 936, growth: -0.3 },
            },
            {
                pageUrl: '/sign-in',
                views: { amount: 1527, growth: 1.1 },
                uniqueVisitor: { amount: 389, growth: 0.8 },
            },
            {
                pageUrl: '/about',
                views: { amount: 2103, growth: -0.9 },
                uniqueVisitor: { amount: 450, growth: -1.5 },
            },
        ],
    },
    thisYear: {
        metrics: {
            visitors: { value: 1749853, growShrink: 12.4 },
            conversionRate: { value: 7.2, growShrink: 0.8 },
            adCampaignClicks: { value: 214987, growShrink: 15.6 },
        },
        webAnalytic: {
            pageView: { value: 420354, growShrink: 4.8 },
            avgTimeOnPage: { value: '3m 18s', growShrink: -0.3 },
            series: [
                {
                    name: 'Natural',
                    data: [
                        50234, 46231, 54322, 61234, 48231, 52312, 57234, 51234,
                        46234, 54312, 61231, 57234,
                    ],
                },
                {
                    name: 'Referral',
                    data: [
                        42312, 41234, 45321, 53212, 48234, 45312, 49234, 42321,
                        51234, 48231, 45312, 50234,
                    ],
                },
                {
                    name: 'Direct',
                    data: [
                        57312, 65234, 61231, 54312, 59234, 64321, 67234, 61231,
                        55234, 59234, 64312, 67231,
                    ],
                },
            ],
            date: [
                'Jan',
                'Feb',
                'Mar',
                'Apr',
                'May',
                'Jun',
                'Jul',
                'Aug',
                'Sep',
                'Oct',
                'Nov',
                'Dec',
            ],
        },
        traffic: [
            {
                source: 'Direct',
                visits: 18000,
                uniqueVisitors: 14500,
                bounceRate: '38%',
                avgSessionDuration: '00:03:50',
                progress: 65,
            },
            {
                source: 'Natural',
                visits: 36000,
                uniqueVisitors: 30000,
                bounceRate: '34%',
                avgSessionDuration: '00:04:25',
                progress: 78,
            },
            {
                source: 'Referral',
                visits: 12000,
                uniqueVisitors: 10200,
                bounceRate: '42%',
                avgSessionDuration: '00:03:15',
                progress: 82,
            },
            {
                source: 'Social Media',
                visits: 24000,
                uniqueVisitors: 21600,
                bounceRate: '48%',
                avgSessionDuration: '00:02:55',
                progress: 45,
            },
            {
                source: 'Email Campaign',
                visits: 9600,
                uniqueVisitors: 8400,
                bounceRate: '28%',
                avgSessionDuration: '00:05:05',
                progress: 60,
            },
        ],
        topChannel: {
            visitors: 930540,
            channels: [
                {
                    id: 'google',
                    name: 'Google',
                    img: '/img/others/google.png',
                    total: 372216,
                    percentage: 40,
                },
                {
                    id: 'instagram',
                    name: 'Instagram',
                    img: '/img/thumbs/instagram.png',
                    total: 279162,
                    percentage: 30,
                },
                {
                    id: 'facebook',
                    name: 'Facebook',
                    img: '/img/thumbs/facebook.png',
                    total: 139581,
                    percentage: 15,
                },
                {
                    id: 'x',
                    name: 'X',
                    img: '/img/thumbs/x.png',
                    total: 120970,
                    percentage: 13,
                },
            ],
        },
        deviceSession: {
            labels: ['Desktop', 'Mobile', 'Tablet'],
            series: [421236, 295596, 177396],
            percentage: [43.5, 30.5, 18.2],
        },
        topPages: [
            {
                pageUrl: '/dashboard',
                views: { amount: 77580, growth: 2.0 },
                uniqueVisitor: { amount: 12936, growth: 1.4 },
            },
            {
                pageUrl: '/affiliate',
                views: { amount: 44244, growth: 1.6 },
                uniqueVisitor: { amount: 9612, growth: 1.1 },
            },
            {
                pageUrl: '/contract',
                views: { amount: 35016, growth: 3.0 },
                uniqueVisitor: { amount: 7860, growth: 1.7 },
            },
            {
                pageUrl: '/products',
                views: { amount: 58584, growth: -0.5 },
                uniqueVisitor: { amount: 11232, growth: -0.2 },
            },
            {
                pageUrl: '/sign-in',
                views: { amount: 18324, growth: 1.3 },
                uniqueVisitor: { amount: 4668, growth: 0.9 },
            },
            {
                pageUrl: '/about',
                views: { amount: 25236, growth: -1.0 },
                uniqueVisitor: { amount: 5412, growth: -1.6 },
            },
        ],
    },
    thisWeek: {
        metrics: {
            visitors: { value: 35200, growShrink: 3.8 },
            conversionRate: { value: 7.1, growShrink: -0.5 },
            adCampaignClicks: { value: 4120, growShrink: 1.9 },
        },
        webAnalytic: {
            pageView: { value: 7450, growShrink: 2.7 },
            avgTimeOnPage: { value: '3m 20s', growShrink: 0.1 },
            series: [
                {
                    name: 'Natural',
                    data: [6543, 5234, 7432, 8123, 6032, 7456, 8223],
                },
                {
                    name: 'Referral',
                    data: [5423, 6123, 4832, 5421, 6832, 7221, 6645],
                },
                {
                    name: 'Direct',
                    data: [8321, 7564, 9234, 10234, 9345, 8732, 9434],
                },
            ],
            date: [
                'Monday',
                'Tuesday',
                'Wednesday',
                'Thursday',
                'Friday',
                'Saturday',
                'Sunday',
            ],
        },
        traffic: [
            {
                source: 'Direct',
                visits: 750,
                uniqueVisitors: 640,
                bounceRate: '39%',
                avgSessionDuration: '00:03:50',
                progress: 61,
            },
            {
                source: 'Natural',
                visits: 1500,
                uniqueVisitors: 1280,
                bounceRate: '36%',
                avgSessionDuration: '00:04:25',
                progress: 74,
            },
            {
                source: 'Referral',
                visits: 500,
                uniqueVisitors: 430,
                bounceRate: '44%',
                avgSessionDuration: '00:03:15',
                progress: 78,
            },
            {
                source: 'Social Media',
                visits: 1000,
                uniqueVisitors: 890,
                bounceRate: '49%',
                avgSessionDuration: '00:02:55',
                progress: 43,
            },
            {
                source: 'Email Campaign',
                visits: 400,
                uniqueVisitors: 350,
                bounceRate: '29%',
                avgSessionDuration: '00:05:10',
                progress: 57,
            },
        ],
        topChannel: {
            visitors: 18090,
            channels: [
                {
                    id: 'google',
                    name: 'Google',
                    img: '/img/others/google.png',
                    total: 7236,
                    percentage: 40,
                },
                {
                    id: 'instagram',
                    name: 'Instagram',
                    img: '/img/thumbs/instagram.png',
                    total: 5427,
                    percentage: 30,
                },
                {
                    id: 'facebook',
                    name: 'Facebook',
                    img: '/img/thumbs/facebook.png',
                    total: 2714,
                    percentage: 15,
                },
                {
                    id: 'x',
                    name: 'X',
                    img: '/img/thumbs/x.png',
                    total: 2353,
                    percentage: 13,
                },
            ],
        },
        deviceSession: {
            labels: ['Desktop', 'Mobile', 'Tablet'],
            series: [8021, 5612, 3457],
            percentage: [44.3, 31.0, 19.1],
        },
        topPages: [
            {
                pageUrl: '/dashboard',
                views: { amount: 1452, growth: 2.2 },
                uniqueVisitor: { amount: 236, growth: 1.5 },
            },
            {
                pageUrl: '/affiliate',
                views: { amount: 879, growth: 1.5 },
                uniqueVisitor: { amount: 191, growth: 1.0 },
            },
            {
                pageUrl: '/contract',
                views: { amount: 698, growth: 2.8 },
                uniqueVisitor: { amount: 157, growth: 1.7 },
            },
            {
                pageUrl: '/products',
                views: { amount: 1165, growth: -0.4 },
                uniqueVisitor: { amount: 223, growth: -0.1 },
            },
            {
                pageUrl: '/sign-in',
                views: { amount: 364, growth: 1.2 },
                uniqueVisitor: { amount: 93, growth: 0.8 },
            },
            {
                pageUrl: '/about',
                views: { amount: 501, growth: -0.8 },
                uniqueVisitor: { amount: 107, growth: -1.3 },
            },
        ],
    },
}

const useAnalyticDashboard = (): AnalyticDashboardState => {
    const [selectedPeriod, setSelectedPeriod] = useState<Period>('thisMonth')

    return {
        data: ANALYTIC_DATA,
        loading: false,
        selectedPeriod,
        setSelectedPeriod,
    }
}

export default useAnalyticDashboard
