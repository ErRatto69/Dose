import { create } from 'zustand';

export type RealtimeStatus = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

interface RealtimeState {
    status: RealtimeStatus;
    setStatus: (status: RealtimeStatus) => void;
}

export const useRealtimeStore = create<RealtimeState>((set) => ({
    status: 'disconnected',
    setStatus: (status) => set({ status }),
}));
