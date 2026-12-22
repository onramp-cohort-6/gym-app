/** The days on screen, as `ddMMyyyy` gym-local query values. */
export interface DateRange {
    from: string
    to: string
}

/** A calendar entry. `start` and `end` are gym wall-clock times with no zone. */
export interface SessionEvent {
    id: string
    title: string
    start: string
    end: string
    extendedProps: { eventColor: string }
}
