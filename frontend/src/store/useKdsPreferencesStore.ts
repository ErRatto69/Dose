import { create } from 'zustand';
import { persist } from 'zustand/middleware';

interface KdsPreferencesState {
    isMuted: boolean;
    toggleMuted: () => void;
    setMuted: (muted: boolean) => void;
}

export const useKdsPreferencesStore = create<KdsPreferencesState>()(
    persist(
        (set) => ({
            isMuted: false,
            toggleMuted: () => set((s) => ({ isMuted: !s.isMuted })),
            setMuted: (muted) => set({ isMuted: muted }),
        }),
        { name: 'dose-kds-preferences' }
    )
);
