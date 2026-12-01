import React, { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
    AlertTriangle,
    ArrowLeft,
    CheckCircle2,
    Clock,
    Droplets,
    Flame,
    ShieldOff,
    Volume2,
    VolumeX,
    Wine,
    X,
} from 'lucide-react';
import { partiesApi } from '@/api/parties.api';
import { queryKeys } from '@/api/queryKeys';
import { usePartyRealtimeRoom } from '@/components/realtime/liveHubContext';
import { useKdsPreferencesStore } from '@/store/useKdsPreferencesStore';
import { usePreferencesStore } from '@/store/usePreferencesStore';
import { formatVolume } from '@/utils/units';
import { unlockKdsAudio } from '@/utils/kdsAudio';
import type { BacSafetyLevel, PartyOrder, PartyOrderStatus } from '@/types';

function getSafetyBadgeStyle(level?: BacSafetyLevel | null, isHidden?: boolean) {
    if (isHidden || !level) {
        return {
            label: isHidden ? 'Safety Hidden' : 'Unknown',
            classes: 'bg-zinc-800 border-white/10 text-zinc-400',
            dot: 'bg-zinc-500',
            needsMocktailPrompt: false,
        };
    }

    switch (level) {
        case 'Sober':
            return {
                label: 'Sober',
                classes: 'bg-zinc-800 border-white/15 text-zinc-200',
                dot: 'bg-zinc-400',
                needsMocktailPrompt: false,
            };
        case 'Safe':
            return {
                label: 'Safe',
                classes: 'bg-emerald-500/15 border-emerald-500/35 text-emerald-300',
                dot: 'bg-emerald-400',
                needsMocktailPrompt: false,
            };
        case 'Caution':
            return {
                label: 'Caution',
                classes: 'bg-amber-500/15 border-amber-500/35 text-amber-300',
                dot: 'bg-amber-400',
                needsMocktailPrompt: false,
            };
        case 'Warning':
            return {
                label: 'Warning',
                classes: 'bg-orange-500/15 border-orange-500/40 text-orange-300',
                dot: 'bg-orange-400',
                needsMocktailPrompt: true,
            };
        case 'Critical':
            return {
                label: 'Critical',
                classes: 'bg-red-500/20 border-red-500/45 text-red-300',
                dot: 'bg-red-500',
                needsMocktailPrompt: true,
            };
    }
}

export const PartyKdsPage: React.FC = () => {
    const { partyId } = useParams<{ partyId: string }>();
    const queryClient = useQueryClient();
    const preferredUnit = usePreferencesStore((s) => s.preferredUnit);
    const isMuted = useKdsPreferencesStore((s) => s.isMuted);
    const toggleMuted = useKdsPreferencesStore((s) => s.toggleMuted);
    const [showCompleted, setShowCompleted] = useState(false);

    usePartyRealtimeRoom(partyId);

    const { data: party } = useQuery({
        queryKey: queryKeys.parties.detail(partyId ?? ''),
        queryFn: () => partiesApi.getPartyDetail(partyId ?? ''),
        enabled: !!partyId,
    });

    const { data: orders = [], isLoading } = useQuery({
        queryKey: queryKeys.parties.orders(partyId ?? ''),
        queryFn: () => partiesApi.getOrders(partyId ?? ''),
        enabled: !!partyId,
    });

    const statusMutation = useMutation({
        mutationFn: ({ orderId, status }: { orderId: string; status: PartyOrderStatus }) =>
            partiesApi.updateOrderStatus(partyId!, orderId, status),
        onSuccess: () => {
            if (partyId) {
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.orders(partyId) });
            }
        },
    });

    const handleToggleMute = async () => {
        await unlockKdsAudio();
        toggleMuted();
    };

    const activeOrders = orders.filter(
        (o) => o.status === 'Pending' || o.status === 'Preparing' || o.status === 'Ready'
    );
    const completedOrders = orders.filter(
        (o) => o.status === 'Served' || o.status === 'Cancelled'
    );

    const renderOrderTicket = (order: PartyOrder) => {
        const safety = getSafetyBadgeStyle(order.guestSafetyLevel, order.isSafetyHidden);

        return (
            <article
                key={order.id}
                onPointerDown={() => void unlockKdsAudio()}
                className={`rounded-2xl bg-[#111114] border overflow-hidden flex flex-col ${
                    order.status === 'Ready'
                        ? 'border-emerald-500/45'
                        : order.status === 'Preparing'
                          ? 'border-amber-500/40'
                          : 'border-white/[0.08]'
                }`}
            >
                {/* Ticket Header */}
                <div className="px-4 py-3.5 border-b border-white/[0.08] flex items-start justify-between gap-2 bg-[#0c0c0f]">
                    <div className="min-w-0">
                        <div className="flex items-center gap-2 flex-wrap">
                            <span className="font-display text-2xl font-extrabold text-white leading-none">
                                {order.drinkName.toUpperCase()}
                            </span>
                            {order.glassType && (
                                <span className="text-[11px] font-bold px-2 py-0.5 rounded-full bg-white/[0.05] border border-white/10 text-zinc-300">
                                    {order.glassType}
                                </span>
                            )}
                        </div>
                        <div className="text-xs text-zinc-400 mt-1 flex items-center gap-2 flex-wrap">
                            <span>
                                For <strong className="text-white">{order.guestUsername}</strong>
                            </span>
                            <span className="tabular-nums text-zinc-500">
                                {new Date(order.createdAt).toLocaleTimeString([], {
                                    hour: '2-digit',
                                    minute: '2-digit',
                                })}
                            </span>
                        </div>
                    </div>

                    <div className="flex flex-col items-end gap-1.5 shrink-0">
                        <span
                            className={`text-[11px] font-bold px-2.5 py-0.5 rounded-full border inline-flex items-center gap-1.5 ${safety.classes}`}
                        >
                            {order.isSafetyHidden ? (
                                <ShieldOff className="w-3 h-3" aria-hidden="true" />
                            ) : (
                                <span className={`w-2 h-2 rounded-full ${safety.dot}`} aria-hidden="true" />
                            )}
                            <span>{safety.label}</span>
                        </span>
                        <span className="text-[11px] font-bold text-zinc-400 uppercase tracking-wider">
                            {order.status}
                        </span>
                    </div>
                </div>

                {/* Safety Prompt on Warning/Critical */}
                {safety.needsMocktailPrompt && order.status !== 'Served' && order.status !== 'Cancelled' && (
                    <div className="px-4 py-2.5 bg-orange-500/10 border-b border-orange-500/25 flex items-center gap-2 text-xs font-semibold text-orange-200">
                        <AlertTriangle className="w-4 h-4 text-orange-400 shrink-0" aria-hidden="true" />
                        <span>
                            Guest is in {safety.label}. Consider offering a Mocktail or{' '}
                            <Droplets className="w-3.5 h-3.5 text-sky-400 inline -mt-0.5" aria-hidden="true" /> water.
                        </span>
                    </div>
                )}

                {/* Ticket Body: Ingredients & Steps */}
                <div className="p-4 space-y-3.5 flex-1">
                    {order.notes && (
                        <div className="rounded-xl bg-[#0c0c0f] border border-white/[0.08] px-3 py-2 text-xs text-amber-200">
                            Note: {order.notes}
                        </div>
                    )}

                    {order.ingredients.length > 0 && (
                        <div className="space-y-1.5">
                            <div className="text-[11px] font-bold text-zinc-400 uppercase tracking-wider">
                                Ingredients
                            </div>
                            <ul className="divide-y divide-white/[0.05] rounded-xl bg-[#0c0c0f] border border-white/[0.06]">
                                {order.ingredients.map((ing, idx) => (
                                    <li
                                        key={`${ing.name}-${idx}`}
                                        className="px-3 py-2 flex items-center justify-between gap-2 text-xs"
                                    >
                                        <span className="text-zinc-200 font-semibold">
                                            {ing.name}
                                            {ing.isOptional && (
                                                <span className="text-zinc-500 ml-1">(optional)</span>
                                            )}
                                        </span>
                                        <span className="text-zinc-300 font-bold tabular-nums shrink-0">
                                            {ing.displayUnitNote || formatVolume(ing.amountCl, preferredUnit)}
                                        </span>
                                    </li>
                                ))}
                            </ul>
                        </div>
                    )}

                    {order.preparationSteps.length > 0 && (
                        <div className="space-y-1.5">
                            <div className="text-[11px] font-bold text-zinc-400 uppercase tracking-wider">
                                Method
                            </div>
                            <ol className="space-y-1 text-xs text-zinc-300 list-decimal list-inside leading-relaxed">
                                {order.preparationSteps.map((step, idx) => (
                                    <li key={idx}>{step}</li>
                                ))}
                            </ol>
                        </div>
                    )}
                </div>

                {/* Ticket Actions */}
                {order.status !== 'Served' && order.status !== 'Cancelled' && (
                    <div className="p-3 border-t border-white/[0.08] bg-[#0c0c0f] flex flex-wrap gap-2">
                        {order.status === 'Pending' && (
                            <button
                                type="button"
                                disabled={statusMutation.isPending}
                                onClick={() =>
                                    statusMutation.mutate({ orderId: order.id, status: 'Preparing' })
                                }
                                className="flex-1 min-h-[42px] px-3 rounded-xl bg-amber-500/20 hover:bg-amber-500/30 border border-amber-500/40 text-xs font-extrabold text-amber-200 inline-flex items-center justify-center gap-1.5 dose-press"
                            >
                                <Flame className="w-3.5 h-3.5" aria-hidden="true" />
                                <span>Prepare</span>
                            </button>
                        )}
                        {(order.status === 'Pending' || order.status === 'Preparing') && (
                            <button
                                type="button"
                                disabled={statusMutation.isPending}
                                onClick={() =>
                                    statusMutation.mutate({ orderId: order.id, status: 'Ready' })
                                }
                                className="flex-1 min-h-[42px] px-3 rounded-xl bg-emerald-500/20 hover:bg-emerald-500/30 border border-emerald-500/40 text-xs font-extrabold text-emerald-200 inline-flex items-center justify-center gap-1.5 dose-press"
                            >
                                <Clock className="w-3.5 h-3.5" aria-hidden="true" />
                                <span>Ready</span>
                            </button>
                        )}
                        <button
                            type="button"
                            disabled={statusMutation.isPending}
                            onClick={() =>
                                statusMutation.mutate({ orderId: order.id, status: 'Served' })
                            }
                            className="flex-1 min-h-[42px] px-3 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white inline-flex items-center justify-center gap-1.5 dose-press"
                        >
                            <CheckCircle2 className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Served &amp; Log</span>
                        </button>
                        <button
                            type="button"
                            disabled={statusMutation.isPending}
                            onClick={() =>
                                statusMutation.mutate({ orderId: order.id, status: 'Cancelled' })
                            }
                            aria-label={`Cancel order for ${order.guestUsername}`}
                            className="w-10 min-h-[42px] rounded-xl bg-[#18181d] border border-white/10 text-zinc-400 hover:text-red-400 flex items-center justify-center dose-press"
                        >
                            <X className="w-4 h-4" aria-hidden="true" />
                        </button>
                    </div>
                )}
            </article>
        );
    };

    return (
        <div className="space-y-6">
            <header className="flex flex-wrap items-center justify-between gap-3 border-b border-white/[0.08] pb-4">
                <div className="flex items-center gap-3 min-w-0">
                    <Link
                        to={`/parties/${partyId}`}
                        className="min-h-[40px] px-3.5 rounded-full bg-[#111114] border border-white/10 text-xs font-bold text-zinc-300 inline-flex items-center gap-1.5 dose-press"
                    >
                        <ArrowLeft className="w-3.5 h-3.5" aria-hidden="true" />
                        <span>Party</span>
                    </Link>
                    <div className="min-w-0">
                        <h1 className="font-display text-2xl sm:text-3xl font-extrabold tracking-wide text-white leading-none truncate">
                            BAR KDS · {party?.name?.toUpperCase() ?? 'LIVE'}
                        </h1>
                        <p className="text-xs text-zinc-400 mt-1 tabular-nums">
                            {activeOrders.length} active ticket{activeOrders.length === 1 ? '' : 's'}
                        </p>
                    </div>
                </div>

                <div className="flex items-center gap-2">
                    <button
                        type="button"
                        onClick={handleToggleMute}
                        aria-label={isMuted ? 'Unmute KDS order chime' : 'Mute KDS order chime'}
                        className={`min-h-[40px] px-3.5 rounded-full border text-xs font-bold inline-flex items-center gap-1.5 dose-press ${
                            isMuted
                                ? 'bg-[#111114] border-white/10 text-zinc-400'
                                : 'bg-emerald-500/15 border-emerald-500/35 text-emerald-300'
                        }`}
                    >
                        {isMuted ? (
                            <VolumeX className="w-4 h-4" aria-hidden="true" />
                        ) : (
                            <Volume2 className="w-4 h-4" aria-hidden="true" />
                        )}
                        <span>{isMuted ? 'Muted' : 'Sound On'}</span>
                    </button>
                </div>
            </header>

            {isLoading ? (
                <div className="p-10 text-center text-xs text-zinc-400">Loading order queue...</div>
            ) : activeOrders.length === 0 ? (
                <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-12 text-center space-y-2">
                    <Wine className="w-9 h-9 text-zinc-600 mx-auto" aria-hidden="true" />
                    <p className="text-sm font-bold text-zinc-300">No active drink orders</p>
                    <p className="text-xs text-zinc-500">
                        New guest orders will appear here in real time with a chime.
                    </p>
                </div>
            ) : (
                <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
                    {activeOrders.map(renderOrderTicket)}
                </div>
            )}

            {completedOrders.length > 0 && (
                <section className="space-y-3 pt-4 border-t border-white/[0.08]">
                    <button
                        type="button"
                        onClick={() => setShowCompleted((s) => !s)}
                        className="text-xs font-bold text-zinc-400 hover:text-white"
                    >
                        {showCompleted ? 'Hide' : 'Show'} completed orders ({completedOrders.length})
                    </button>
                    {showCompleted && (
                        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4 opacity-75">
                            {completedOrders.map(renderOrderTicket)}
                        </div>
                    )}
                </section>
            )}
        </div>
    );
};
