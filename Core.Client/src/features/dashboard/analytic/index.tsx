import Loading from '@/kit/shared/Loading'
import AnalyticHeader from './sections/AnalyticHeader'
import Metrics from './sections/Metrics'
import WebAnalytic from './sections/WebAnalytic'
import Traffic from './sections/Traffic'
import TopChannel from './sections/TopChannel'
import DeviceSession from './sections/DeviceSession'
import TopPerformingPages from './sections/TopPerformingPages'
import useAnalyticDashboard from './hooks'

const AnalyticDashboard = () => {
    const { data, loading, selectedPeriod, setSelectedPeriod } =
        useAnalyticDashboard()

    return (
        <Loading loading={loading}>
            {data && (
                <div className="flex flex-col gap-4">
                    <AnalyticHeader
                        selectedPeriod={selectedPeriod}
                        onSelectedPeriodChange={setSelectedPeriod}
                    />
                    <div className="flex flex-col 2xl:grid grid-cols-4 gap-4">
                        <div className="col-span-4 2xl:col-span-3">
                            <WebAnalytic
                                data={data[selectedPeriod].webAnalytic}
                            />
                        </div>
                        <div className="2xl:col-span-1">
                            <Metrics
                                data={data[selectedPeriod].metrics}
                                selectedPeriod={selectedPeriod}
                            />
                        </div>
                    </div>
                    <div className="grid grid-cols-12 gap-4">
                        <div className="col-span-12 md:col-span-6 xl:col-span-4">
                            <TopPerformingPages
                                data={data[selectedPeriod].topPages}
                            />
                        </div>
                        <div className="col-span-12 md:col-span-6 xl:col-span-4">
                            <DeviceSession
                                data={data[selectedPeriod].deviceSession}
                            />
                        </div>
                        <div className="col-span-12 xl:col-span-4">
                            <TopChannel
                                data={data[selectedPeriod].topChannel}
                            />
                        </div>
                        <div className="col-span-12">
                            <Traffic data={data[selectedPeriod].traffic} />
                        </div>
                    </div>
                </div>
            )}
        </Loading>
    )
}

export default AnalyticDashboard
