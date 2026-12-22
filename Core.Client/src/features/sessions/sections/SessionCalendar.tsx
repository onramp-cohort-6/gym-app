import { useTranslation } from 'react-i18next'
import CalendarView from '@/kit/shared/CalendarView'
import { calendarDay } from '../hooks/time'
import type { SessionCalendarProps } from '../interfaces'

const EVENT_BACKGROUND: Record<string, string> = {
    blue: 'bg-[#bce9fb]',
    green: 'bg-[#bee9d3]',
    red: 'bg-[#fbddd9]',
}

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
            // Taller rows, so a 45 minute session has room for its two lines.
            slotDuration="00:15:00"
            slotLabelInterval="01:00"
            // The kit's own event layout cuts the text off in a narrow week column.
            eventContent={({ event, timeText }) => (
                <div
                    className={`h-full w-full overflow-hidden rounded px-1 text-xs leading-tight text-gray-900 ${EVENT_BACKGROUND[event.extendedProps.eventColor]}`}
                    title={`${timeText} ${event.title} · ${event.extendedProps.detail}`}
                >
                    <div className="truncate font-bold">{event.title}</div>
                    <div className="truncate">{event.extendedProps.detail}</div>
                </div>
            )}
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
