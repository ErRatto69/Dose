import { create } from 'zustand';

interface UiDrawerState {
    isNotificationsOpen: boolean;
    openNotifications: () => void;
    closeNotifications: () => void;
    toggleNotifications: () => void;
}

export const useUiDrawerStore = create<UiDrawerState>((set) => ({
    isNotificationsOpen: false,
    openNotifications: () => set({ isNotificationsOpen: true }),
    closeNotifications: () => set({ isNotificationsOpen: false }),
    toggleNotifications: () => set((s) => ({ isNotificationsOpen: !s.isNotificationsOpen })),
}));
