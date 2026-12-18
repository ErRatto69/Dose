import React, { useEffect, useState } from 'react';
import {
    HubConnection,
    HubConnectionBuilder,
    HubConnectionState,
    LogLevel,
} from '@microsoft/signalr';
import { useQueryClient } from '@tanstack/react-query';
import { useAuthStore } from '@/store/useAuthStore';
import { useRealtimeStore } from '@/store/useRealtimeStore';
import { useKdsPreferencesStore } from '@/store/useKdsPreferencesStore';
import { queryKeys } from '@/api/queryKeys';
import { playNewOrderChime } from '@/utils/kdsAudio';
import { LiveHubContext } from './liveHubContext';
import type { BacStatus, PartyOrder } from '@/types';

function resolveHubUrl(): string {
    const configuredApiBase = import.meta.env.VITE_API_BASE_URL?.trim();
    if (configuredApiBase) {
        const stripped = configuredApiBase.replace(/\/api\/?$/i, '').replace(/\/+$/, '');
        return `${stripped}/hubs/live`;
    }
    const base = import.meta.env.BASE_URL || '/';
    return `${base}hubs/live`;
}

export const LiveHubProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
    const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
    const token = useAuthStore((s) => s.token);
    const setStatus = useRealtimeStore((s) => s.setStatus);
    const queryClient = useQueryClient();
    const [activeConnection, setActiveConnection] = useState<HubConnection | null>(null);

    useEffect(() => {
        if (!isAuthenticated || !token) {
            setStatus('disconnected');
            return;
        }

        let isDisposed = false;
        setStatus('connecting');

        const connection = new HubConnectionBuilder()
            .withUrl(resolveHubUrl(), {
                accessTokenFactory: () => localStorage.getItem('dose_token') ?? '',
            })
            .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
            .configureLogging(LogLevel.Warning)
            .build();

        connection.on('NotificationReceived', () => {
            queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() });
        });

        connection.on('FriendshipUpdated', () => {
            queryClient.invalidateQueries({ queryKey: queryKeys.friends.all() });
        });

        connection.on('PartyUpdated', (partyId: string) => {
            queryClient.invalidateQueries({ queryKey: queryKeys.parties.list() });
            if (partyId) {
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.detail(partyId) });
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.leaderboard(partyId) });
            }
        });

        connection.on('PartyClosed', (partyId: string) => {
            queryClient.invalidateQueries({ queryKey: queryKeys.parties.list() });
            if (partyId) {
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.detail(partyId) });
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.orders(partyId) });
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.leaderboard(partyId) });
            }
        });

        connection.on('PartyOrderCreated', (order: PartyOrder) => {
            if (order?.partyId) {
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.orders(order.partyId) });
                const currentUserId = useAuthStore.getState().user?.id;
                if (!useKdsPreferencesStore.getState().isMuted && order.guestUserId !== currentUserId) {
                    playNewOrderChime();
                }
            }
        });

        connection.on('PartyOrderUpdated', (order: PartyOrder) => {
            if (order?.partyId) {
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.orders(order.partyId) });
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.leaderboard(order.partyId) });
            }
        });

        connection.on('BacUpdated', (bacStatus: BacStatus) => {
            queryClient.setQueryData(queryKeys.bac.me(), bacStatus);
            queryClient.invalidateQueries({ queryKey: queryKeys.gamification.monthlyBadges() });
            queryClient.invalidateQueries({ queryKey: queryKeys.gamification.passport() });
            queryClient.invalidateQueries({ queryKey: ['parties', 'leaderboard'] });
        });

        connection.onreconnecting(() => {
            if (!isDisposed) setStatus('reconnecting');
        });

        connection.onreconnected(() => {
            if (!isDisposed) {
                setStatus('connected');
                queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() });
                queryClient.invalidateQueries({ queryKey: queryKeys.friends.all() });
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.all() });
            }
        });

        connection.onclose(() => {
            if (!isDisposed) setStatus('disconnected');
        });

        connection
            .start()
            .then(() => {
                if (!isDisposed) {
                    setActiveConnection(connection);
                    setStatus('connected');
                }
            })
            .catch(() => {
                if (!isDisposed) setStatus('disconnected');
            });

        return () => {
            isDisposed = true;
            setStatus('disconnected');
            setActiveConnection(null);
            if (connection.state !== HubConnectionState.Disconnected) {
                void connection.stop();
            }
        };
    }, [isAuthenticated, token, queryClient, setStatus]);

    return (
        <LiveHubContext.Provider value={{ connection: activeConnection }}>
            {children}
        </LiveHubContext.Provider>
    );
};
