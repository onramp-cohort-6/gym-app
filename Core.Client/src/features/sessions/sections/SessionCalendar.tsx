import { useTranslation } from 'react-i18next'
import CalendarView from '@/kit/shared/CalendarView'
import { calendarDay } from '../hooks/time'
import type { SessionCalendarProps } from '../interfaces'

/** Week and day views only: the sessions endpoint serves at most 31 days. */
const SessionCalendar = ({
    events,
    onRangeChange,
    onSelect,
}: SessionCalendarProps) => {
    const { t, i18n } = useTranslation()

    return (
        <CalendarView
            initialView="timeGridWeek"
            timeZone="UTC"
            locale={i18n.language}
            direction={i18n.dir()}
            firstDay={1}
            allDaySlot={false}
            slotMinTime="05:00:00"
            slotEventOverlap={false}
            height="auto"
            headerToolbar={{
                left: 'title',
                center: '',
                right: 'timeGridWeek,timeGridDay prev,today,next',
            }}
            buttonText={{
                week: t('gymSessions.week'),
                day: t('gymSessions.day'),
                today: t('gymSessions.today'),
            }}
            events={events}
            eventClick={(info) => onSelect(info.event.id)}
            datesSet={(info) =>
                onRangeChange({
                    from: calendarDay(info.start),
                    // FullCalendar's end is the day after the last one shown.
                    to: calendarDay(new Date(info.end.getTime() - 1)),
                })
            }
        />
    )
}

export default SessionCalendar
