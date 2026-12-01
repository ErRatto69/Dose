import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bell, CheckCheck, UserPlus, Users, Wine } from 'lucide-react';
import { notificationsApi } from '@/api/notifications.api';
import { queryKeys } from '@/api/queryKeys';
import { ModalShell } from '@/components/common/ModalShell';
import { useUiDrawerStore } from '@/store/useUiDrawerStore';
import type { NotificationItem } from '@/types';

function formatRelativeTime(iso: string): string {
    const diffMs = Date.now() - new Date(iso).getTime();
    const mins = Math.max(0, Math.floor(diffMs / 60000));
    if (mins < 1) return 'Just now';
    if (mins < 60) return `${mins}m ago`;
    const hours = Math.floor(mins / 60);
    if (hours < 24) return `${hours}h ago`;
    const days = Math.floor(hours / 24);
    return `${days}d ago`;
}

function getNotificationIcon(type: NotificationItem['type']) {
    switch (type) {
        case 'FriendRequestReceived':
        case 'FriendRequestAccepted':
            return UserPlus;
        case 'PartyInviteReceived':
        case 'PartyBartenderAssigned':
        case 'PartyBartenderRevoked':
        case 'PartyClosed':
            return Users;
        default:
            return Wine;
    }
}

export const NotificationsDrawer: React.FC = () => {
    const isOpen = useUiDrawerStore((s) => s.isNotificationsOpen);
    const close = useUiDrawerStore((s) => s.closeNotifications);
    const [unreadOnly, setUnreadOnly] = useState(false);
    const navigate = useNavigate();
    const queryClient = useQueryClient();

    const { data, isLoading } = useQuery({
        queryKey: queryKeys.notifications.list(1, unreadOnly),
        queryFn: () => notificationsApi.getNotifications(1, 30, unreadOnly),
        enabled: isOpen,
    });

    const markReadMutation = useMutation({
        mutationFn: (id: string) => notificationsApi.markAsRead(id),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() });
        },
    });

    const markAllMutation = useMutation({
        mutationFn: () => notificationsApi.markAllAsRead(),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: queryKeys.notifications.all() });
        },
    });

    const handleNotificationClick = (item: NotificationItem) => {
        if (!item.isRead) {
            markReadMutation.mutate(item.id);
        }

        if (item.type === 'FriendRequestReceived' || item.type === 'FriendRequestAccepted') {
            close();
            navigate('/friends');
            return;
        }

        if (
            item.type === 'PartyInviteReceived' ||
            item.type === 'PartyBartenderAssigned' ||
            item.type === 'PartyBartenderRevoked' ||
            item.type === 'PartyOrderServed' ||
            item.type === 'PartyClosed'
        ) {
            close();
            try {
                const payload = item.payloadJson ? (JSON.parse(item.payloadJson) as { partyId?: string }) : null;
                if (payload?.partyId) {
                    navigate(`/parties/${payload.partyId}`);
                    return;
                }
            } catch {
                // Fallback to parties hub
            }
            navigate('/parties');
        }
    };

    const items = data?.items ?? [];
    const unreadCount = data?.unreadCount ?? 0;

    return (
        <ModalShell
            isOpen={isOpen}
            onClose={close}
            title="NOTIFICATIONS"
            subtitle={<span className="tabular-nums">{unreadCount} unread</span>}
            maxWidthClass="sm:max-w-lg"
            subheader={
                <div className="px-5 py-2.5 flex items-center justify-between gap-2">
                    <div className="flex items-center gap-2">
                        <button
                            type="button"
                            onClick={() => setUnreadOnly(false)}
                            className={`min-h-[34px] px-3 rounded-full text-xs font-bold transition-colors ${
                                !unreadOnly
                                    ? 'bg-red-600 text-white'
                                    : 'bg-[#0c0c0f] text-zinc-400 hover:text-zinc-200 border border-white/[0.08]'
                            }`}
                        >
                            All
                        </button>
                        <button
                            type="button"
                            onClick={() => setUnreadOnly(true)}
                            className={`min-h-[34px] px-3 rounded-full text-xs font-bold transition-colors ${
                                unreadOnly
                                    ? 'bg-red-600 text-white'
                                    : 'bg-[#0c0c0f] text-zinc-400 hover:text-zinc-200 border border-white/[0.08]'
                            }`}
                        >
                            Unread
                        </button>
                    </div>
                    {unreadCount > 0 && (
                        <button
                            type="button"
                            onClick={() => markAllMutation.mutate()}
                            disabled={markAllMutation.isPending}
                            className="min-h-[34px] px-3 rounded-full bg-[#18181d] hover:bg-white/[0.08] border border-white/10 text-xs font-bold text-zinc-200 flex items-center gap-1.5 dose-press"
                        >
                            <CheckCheck className="w-3.5 h-3.5 text-emerald-400" aria-hidden="true" />
                            <span>Mark all read</span>
                        </button>
                    )}
                </div>
            }
        >
            <div className="divide-y divide-white/[0.06]">
                {isLoading ? (
                    <div className="p-8 text-center text-xs text-zinc-400">
                        Loading notifications...
                    </div>
                ) : items.length === 0 ? (
                    <div className="p-10 text-center space-y-2">
                        <Bell className="w-8 h-8 text-zinc-600 mx-auto" aria-hidden="true" />
                        <p className="text-sm font-bold text-zinc-300">No notifications</p>
                        <p className="text-xs text-zinc-500">
                            {unreadOnly
                                ? 'You are all caught up.'
                                : 'Friend requests and live party updates will appear here.'}
                        </p>
                    </div>
                ) : (
                    items.map((item) => {
                        const Icon = getNotificationIcon(item.type);
                        return (
                            <button
                                key={item.id}
                                type="button"
                                onClick={() => handleNotificationClick(item)}
                                className={`w-full text-left px-5 py-3.5 flex items-start gap-3 transition-colors hover:bg-white/[0.03] ${
                                    !item.isRead ? 'bg-red-600/[0.04]' : ''
                                }`}
                            >
                                <div
                                    className={`w-9 h-9 rounded-xl shrink-0 flex items-center justify-center border ${
                                        !item.isRead
                                            ? 'bg-red-600/15 border-red-500/35 text-red-400'
                                            : 'bg-[#0c0c0f] border-white/[0.08] text-zinc-400'
                                    }`}
                                >
                                    <Icon className="w-4 h-4" aria-hidden="true" />
                                </div>
                                <div className="flex-1 min-w-0">
                                    <div className="flex items-center justify-between gap-2">
                                        <span className="text-xs font-bold text-white truncate">
                                            {item.title}
                                        </span>
                                        <span className="text-[11px] text-zinc-500 tabular-nums shrink-0">
                                            {formatRelativeTime(item.createdAt)}
                                        </span>
                                    </div>
                                    <p className="text-xs text-zinc-300 mt-0.5 leading-relaxed">
                                        {item.body}
                                    </p>
                                </div>
                                {!item.isRead && (
                                    <span
                                        className="w-2 h-2 rounded-full bg-red-500 shrink-0 mt-1.5"
                                        aria-label="Unread"
                                    />
                                )}
                            </button>
                        );
                    })
                )}
            </div>
        </ModalShell>
    );
};
