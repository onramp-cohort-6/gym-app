import { create } from 'zustand'
import { onSessionLifecycleEvent } from '@/auth/sessionLifecycle'

type NotificationStore = {
    unreadCount: number
    setUnreadCount: (count: number) => void
    increment: () => void
    decrement: () => void
}

export const useNotificationStore = create<NotificationStore>((set) => ({
    unreadCount: 0,
    setUnreadCount: (count) => set({ unreadCount: count }),
    increment: () => set((s) => ({ unreadCount: s.unreadCount + 1 })),
    decrement: () =>
        set((s) => ({ unreadCount: Math.max(0, s.unreadCount - 1) })),
}))

// The unread count is scoped to the signed-in session — drop it at every
// session boundary so the next user (or workspace) never sees the previous
// one's badge until their real count arrives over the hub.
// This is the starter's own consumer of the session-lifecycle registry:
// downstream apps reset their scoped caches the same way instead of
// editing AuthProvider.
onSessionLifecycleEvent(() => useNotificationStore.setState({ unreadCount: 0 }))
