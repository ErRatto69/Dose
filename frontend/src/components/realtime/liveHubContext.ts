import { createContext, useContext, useEffect } from 'react';
import { HubConnection, HubConnectionState } from '@microsoft/signalr';
import { useRealtimeStore } from '@/store/useRealtimeStore';

export interface LiveHubContextValue {
    connection: HubConnection | null;
}

export const LiveHubContext = createContext<LiveHubContextValue>({ connection: null });

export function usePartyRealtimeRoom(partyId?: string) {
    const { connection } = useContext(LiveHubContext);
    const status = useRealtimeStore((s) => s.status);

    useEffect(() => {
        if (!partyId || !connection || status !== 'connected') return;
        if (connection.state !== HubConnectionState.Connected) return;

        void connection.invoke('JoinPartyGroup', partyId).catch(() => {
            // Ignore transient join failure
        });

        return () => {
            if (connection.state === HubConnectionState.Connected) {
                void connection.invoke('LeavePartyGroup', partyId).catch(() => {
                    // Ignore transient leave failure
                });
            }
        };
    }, [partyId, connection, status]);
}
