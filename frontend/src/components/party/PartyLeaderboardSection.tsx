import React from 'react';
import {
    AlertCircle,
    Clock,
    Crown,
    Martini,
    RefreshCw,
    Trophy,
} from 'lucide-react';
import { useAuthStore } from '@/store/useAuthStore';
import { usePreferencesStore } from '@/store/usePreferencesStore';
import { formatVolume, normalizeUnit } from '@/utils/units';
import type {
    PartyLeaderboardEntry,
    PartyLeaderboardResponse,
    PartyRole,
    PartyStatus,
} from '@/types';

interface PartyLeaderboardSectionProps {
    data?: PartyLeaderboardResponse;
    partyStatus: PartyStatus;
    isLoading: boolean;
    isError: boolean;
    onRetry?: () => void;
    currentUserId?: string;
}

function formatLastDrinkRelative(iso?: string | null): string | null {
    if (!iso) return null;
    const timestamp = Date.parse(iso);
    if (!Number.isFinite(timestamp)) return null;
    const diffMins = Math.max(0, Math.floor((Date.now() - timestamp) / 60_000));
    if (diffMins < 1) return 'just now';
    if (diffMins < 60) return `${diffMins}m ago`;
    const hours = Math.floor(diffMins / 60);
    if (hours < 24) return `${hours}h ago`;
    return `${Math.floor(hours / 24)}d ago`;
}

function renderRoleBadge(role: PartyRole): React.ReactNode {
    if (role === 'Host') {
        return (
            <span className="text-[11px] font-bold px-2 py-0.5 rounded-full border inline-flex items-center gap-1 bg-red-600/15 border-red-500/35 text-red-300 shrink-0">
                <Crown className="w-3 h-3" aria-hidden="true" />
                <span>Host</span>
            </span>
        );
    }

    if (role === 'Bartender') {
        return (
            <span className="text-[11px] font-bold px-2 py-0.5 rounded-full border inline-flex items-center gap-1 bg-amber-500/15 border-amber-500/35 text-amber-300 shrink-0">
                <Martini className="w-3 h-3" aria-hidden="true" />
                <span>Bartender</span>
            </span>
        );
    }

    return null;
}

function renderYouBadge(isMe: boolean): React.ReactNode {
    if (!isMe) return null;
    return (
        <span className="text-[11px] font-bold px-2 py-0.5 rounded-full bg-red-600/20 border border-red-500/40 text-red-200 shrink-0">
            You
        </span>
    );
}

export const PartyLeaderboardSection: React.FC<PartyLeaderboardSectionProps> = ({
    data,
    partyStatus,
    isLoading,
    isError,
    onRetry,
    currentUserId,
}) => {
    const authUserId = useAuthStore((s) => s.user?.id);
    const preferredUnit = usePreferencesStore((s) => s.preferredUnit);
    const activeUserId = currentUserId ?? authUserId;
    const resolvedStatus = partyStatus;
    const entries = data?.entries ?? [];

    const totalDrinks =
        data?.totalPartyDrinks ??
        entries.reduce((sum, entry) => sum + entry.drinksCount, 0);
    const totalVolumeCl =
        data?.totalPartyVolumeCl ??
        entries.reduce((sum, entry) => sum + entry.totalVolumeCl, 0);
    const activeDrinkersCount = entries.filter((entry) => entry.drinksCount > 0).length;

    const formatPartyVolume = (amountCl: number): string => {
        if (amountCl <= 0) {
            return `0 ${normalizeUnit(preferredUnit)}`;
        }
        return formatVolume(amountCl, preferredUnit);
    };

    const renderStandingsRow = (entry: PartyLeaderboardEntry) => {
        const isMe = !!activeUserId && entry.userId === activeUserId;
        const lastDrink = formatLastDrinkRelative(entry.lastDrinkAtUtc);

        return (
            <div
                key={entry.userId}
                className={`px-4 py-3.5 flex items-center justify-between gap-3 ${
                    isMe ? 'bg-red-600/[0.07]' : ''
                }`}
            >
                <div className="flex items-center gap-3 min-w-0">
                    <span
                        className={`w-7 h-7 rounded-lg flex items-center justify-center text-xs font-extrabold tabular-nums shrink-0 ${
                            entry.rank === 1
                                ? 'bg-red-600 text-white'
                                : entry.rank === 2
                                  ? 'bg-zinc-200 text-zinc-950'
                                  : entry.rank === 3
                                    ? 'bg-amber-600 text-white'
                                    : 'bg-[#0c0c0f] border border-white/[0.08] text-zinc-300'
                        }`}
                    >
                        #{entry.rank}
                    </span>

                    <div className="min-w-0">
                        <div className="flex flex-wrap items-center gap-1.5">
                            <strong className="text-sm font-bold text-white truncate">
                                {entry.username}
                            </strong>
                            {renderYouBadge(isMe)}
                            {renderRoleBadge(entry.role)}
                        </div>
                        <div className="text-[11px] text-zinc-400 mt-0.5 tabular-nums flex flex-wrap items-center gap-1.5">
                            <span>
                                {entry.drinksCount} {entry.drinksCount === 1 ? 'drink' : 'drinks'}
                            </span>
                            {lastDrink && (
                                <>
                                    <span aria-hidden="true">·</span>
                                    <span>{lastDrink}</span>
                                </>
                            )}
                        </div>
                    </div>
                </div>

                <div className="text-right shrink-0">
                    <strong className="text-sm font-extrabold text-white tabular-nums block leading-tight">
                        {formatPartyVolume(entry.totalVolumeCl)}
                    </strong>
                    <span className="text-[11px] font-bold text-red-400 tabular-nums block mt-0.5">
                        {entry.totalPureAlcoholGrams.toFixed(1)} g
                    </span>
                </div>
            </div>
        );
    };

    const first = entries[0];
    const runnersUp = entries.slice(1, 3);
    const rest = entries.slice(3);

    return (
        <section
            className="space-y-4"
            aria-busy={isLoading}
            aria-label="Party leaderboard"
        >
            <div className="flex flex-wrap items-center justify-between gap-2.5">
                <div className="flex items-center gap-2">
                    <Trophy className="w-4 h-4 text-red-400" aria-hidden="true" />
                    <h2 className="font-display text-2xl font-extrabold tracking-wide text-white">
                        PARTY LEADERBOARD
                    </h2>
                </div>

                {!isLoading && !isError && (resolvedStatus !== 'Scheduled' || totalDrinks > 0) && (
                    <div className="inline-flex items-center gap-2.5 px-3.5 py-1.5 rounded-full bg-[#111114] border border-white/[0.08] text-xs font-bold tabular-nums">
                        <span className="text-zinc-400">
                            Total Drinks{' '}
                            <span className="text-white font-extrabold">{totalDrinks}</span>
                        </span>
                        <span className="text-white/15" aria-hidden="true">·</span>
                        <span className="text-red-400 font-extrabold">
                            {formatPartyVolume(totalVolumeCl)}
                        </span>
                    </div>
                )}
            </div>

            {isLoading ? (
                <div className="rounded-2xl bg-[#111114] border border-white/[0.08] divide-y divide-white/[0.06] overflow-hidden">
                    {[0, 1, 2].map((idx) => (
                        <div key={idx} className="px-4 py-4 flex items-center justify-between gap-4">
                            <div className="flex items-center gap-3 min-w-0 flex-1">
                                <div className="w-7 h-7 rounded-lg bg-[#18181d] shrink-0" />
                                <div className="space-y-2 flex-1 max-w-[180px]">
                                    <div className="h-3.5 w-28 rounded bg-[#18181d]" />
                                    <div className="h-2.5 w-20 rounded bg-[#18181d]" />
                                </div>
                            </div>
                            <div className="space-y-2 shrink-0">
                                <div className="h-3.5 w-14 rounded bg-[#18181d] ml-auto" />
                                <div className="h-2.5 w-10 rounded bg-[#18181d] ml-auto" />
                            </div>
                        </div>
                    ))}
                </div>
            ) : isError ? (
                <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-6 text-center space-y-3">
                    <AlertCircle className="w-6 h-6 text-red-400 mx-auto" aria-hidden="true" />
                    <div className="space-y-1">
                        <p className="text-sm font-bold text-white">
                            Unable to load party leaderboard
                        </p>
                        <p className="text-xs text-zinc-400">
                            Something went wrong while fetching party standings.
                        </p>
                    </div>
                    {onRetry && (
                        <button
                            type="button"
                            onClick={onRetry}
                            className="min-h-[40px] px-4 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white inline-flex items-center gap-1.5 dose-press"
                        >
                            <RefreshCw className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Retry</span>
                        </button>
                    )}
                </div>
            ) : entries.length === 0 || totalDrinks === 0 ? (
                resolvedStatus === 'Scheduled' ? (
                    <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-8 text-center space-y-2">
                        <Clock className="w-6 h-6 text-amber-400 mx-auto" aria-hidden="true" />
                        <p className="text-sm font-bold text-white">Party hasn&apos;t started yet</p>
                        <p className="text-xs text-zinc-400">
                            Standings will appear here once the party starts and drinks are logged.
                        </p>
                    </div>
                ) : (
                    <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-8 text-center space-y-2">
                        <Trophy className="w-6 h-6 text-zinc-500 mx-auto" aria-hidden="true" />
                        <p className="text-sm font-bold text-white">No drinks logged yet</p>
                        <p className="text-xs text-zinc-400">
                            {resolvedStatus === 'Closed'
                                ? 'No drinks were logged during this party.'
                                : 'Order from the bar or log a pour to open the board.'}
                        </p>
                    </div>
                )
            ) : activeDrinkersCount >= 3 && first ? (
                <div className="space-y-4">
                    <div className="rounded-2xl bg-[#111114] border border-white/[0.08] overflow-hidden">
                        {/* #1 Leader Featured Row */}
                        {(() => {
                            const isFirstMe = !!activeUserId && first.userId === activeUserId;
                            const firstLastDrink = formatLastDrinkRelative(first.lastDrinkAtUtc);

                            return (
                                <div
                                    className={`p-5 bg-gradient-to-br from-red-950/35 via-[#141419] to-[#111114] flex flex-col sm:flex-row sm:items-center justify-between gap-4 ${
                                        isFirstMe ? 'ring-1 ring-inset ring-red-500/30' : ''
                                    }`}
                                >
                                    <div className="space-y-2 min-w-0">
                                        <div className="flex flex-wrap items-center gap-2">
                                            <span className="px-2.5 py-0.5 rounded-full bg-red-600 text-white text-xs font-extrabold tabular-nums">
                                                #{first.rank} Leader
                                            </span>
                                            <span className="text-xs text-zinc-300 tabular-nums">
                                                {first.drinksCount}{' '}
                                                {first.drinksCount === 1 ? 'drink' : 'drinks'}
                                            </span>
                                            {firstLastDrink && (
                                                <span className="text-xs text-zinc-400 tabular-nums">
                                                    · {firstLastDrink}
                                                </span>
                                            )}
                                        </div>

                                        <div className="flex flex-wrap items-center gap-2">
                                            <h3 className="font-display text-3xl font-extrabold tracking-wide text-white truncate">
                                                {first.username}
                                            </h3>
                                            {renderYouBadge(isFirstMe)}
                                            {renderRoleBadge(first.role)}
                                        </div>
                                    </div>

                                    <div className="sm:text-right shrink-0 space-y-1">
                                        <span className="text-[11px] text-zinc-400 block">
                                            Volume Poured
                                        </span>
                                        <strong className="text-2xl sm:text-3xl font-extrabold text-white tabular-nums block leading-none">
                                            {formatPartyVolume(first.totalVolumeCl)}
                                        </strong>
                                        <span className="text-xs font-bold text-red-400 tabular-nums block pt-0.5">
                                            {first.totalPureAlcoholGrams.toFixed(1)} g ethanol
                                        </span>
                                    </div>
                                </div>
                            );
                        })()}

                        {/* #2 and #3 Runners-Up Split */}
                        {runnersUp.length > 0 && (
                            <div className="grid grid-cols-2 divide-x divide-white/[0.08] border-t border-white/[0.08]">
                                {runnersUp.map((entry) => {
                                    const isMe = !!activeUserId && entry.userId === activeUserId;
                                    return (
                                        <div
                                            key={entry.userId}
                                            className={`p-3.5 sm:p-4 flex flex-col justify-between gap-3 ${
                                                isMe ? 'bg-red-600/[0.07]' : ''
                                            }`}
                                        >
                                            <div className="space-y-1.5 min-w-0">
                                                <div className="flex items-center justify-between gap-1">
                                                    <span
                                                        className={`px-2 py-0.5 rounded-full text-[11px] font-extrabold tabular-nums ${
                                                            entry.rank === 2
                                                                ? 'bg-zinc-200 text-zinc-950'
                                                                : 'bg-amber-600 text-white'
                                                        }`}
                                                    >
                                                        #{entry.rank}
                                                    </span>
                                                    <span className="text-[11px] text-zinc-400 tabular-nums">
                                                        {entry.drinksCount}{' '}
                                                        {entry.drinksCount === 1 ? 'drink' : 'drinks'}
                                                    </span>
                                                </div>

                                                <h3 className="font-display text-xl font-bold tracking-wide text-white truncate">
                                                    {entry.username}
                                                </h3>

                                                {(isMe || entry.role !== 'Guest') && (
                                                    <div className="flex flex-wrap items-center gap-1">
                                                        {renderYouBadge(isMe)}
                                                        {renderRoleBadge(entry.role)}
                                                    </div>
                                                )}
                                            </div>

                                            <div className="pt-2.5 border-t border-white/[0.06] flex items-baseline justify-between gap-2">
                                                <div className="min-w-0">
                                                    <span className="text-[10px] text-zinc-400 block">
                                                        Volume
                                                    </span>
                                                    <strong className="text-sm font-extrabold text-white tabular-nums">
                                                        {formatPartyVolume(entry.totalVolumeCl)}
                                                    </strong>
                                                </div>
                                                <div className="text-right shrink-0">
                                                    <span className="text-[10px] text-zinc-400 block">
                                                        Ethanol
                                                    </span>
                                                    <strong className="text-xs font-extrabold text-red-400 tabular-nums">
                                                        {entry.totalPureAlcoholGrams.toFixed(1)} g
                                                    </strong>
                                                </div>
                                            </div>
                                        </div>
                                    );
                                })}
                            </div>
                        )}
                    </div>

                    {rest.length > 0 && (
                        <div className="rounded-2xl bg-[#111114] border border-white/[0.08] divide-y divide-white/[0.06] overflow-hidden">
                            {rest.map(renderStandingsRow)}
                        </div>
                    )}
                </div>
            ) : (
                <div className="rounded-2xl bg-[#111114] border border-white/[0.08] divide-y divide-white/[0.06] overflow-hidden">
                    {entries.map(renderStandingsRow)}
                </div>
            )}
        </section>
    );
};
