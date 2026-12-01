import React, { useState } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import { Droplets, Sparkles, Users } from 'lucide-react';
import { batchPlannerApi } from '@/api/batchPlanner.api';
import { friendsApi } from '@/api/friends.api';
import { queryKeys } from '@/api/queryKeys';
import { ModalShell } from '@/components/common/ModalShell';
import { usePreferencesStore } from '@/store/usePreferencesStore';
import { formatVolume } from '@/utils/units';
import type { BatchMode, BatchRecommendResponse } from '@/types';

interface BatchPlannerModalProps {
    isOpen: boolean;
    onClose: () => void;
}

export const BatchPlannerModal: React.FC<BatchPlannerModalProps> = ({ isOpen, onClose }) => {
    const preferredUnit = usePreferencesStore((s) => s.preferredUnit);
    const [mode, setMode] = useState<BatchMode>('Random');
    const [headcount, setHeadcount] = useState(6);
    const [useMyCabinetOnly, setUseMyCabinetOnly] = useState(false);
    const [selectedFriendIds, setSelectedFriendIds] = useState<Set<string>>(new Set());
    const [result, setResult] = useState<BatchRecommendResponse | null>(null);
    const [errorMsg, setErrorMsg] = useState<string | null>(null);

    const { data: friendsOverview } = useQuery({
        queryKey: queryKeys.friends.list(),
        queryFn: friendsApi.getOverview,
        enabled: isOpen && mode === 'Friends',
    });

    const recommendMutation = useMutation({
        mutationFn: () =>
            batchPlannerApi.recommend({
                mode,
                headcount,
                useMyCabinetOnly,
                friendUserIds: mode === 'Friends' ? Array.from(selectedFriendIds) : undefined,
            }),
        onSuccess: (data) => {
            setErrorMsg(null);
            setResult(data);
        },
        onError: (err: unknown) => {
            const msg =
                (err as { response?: { data?: { detail?: string } } })?.response?.data?.detail ??
                'Could not generate batch recommendations.';
            setErrorMsg(msg);
        },
    });

    const friends = friendsOverview?.friends ?? [];

    return (
        <ModalShell
            isOpen={isOpen}
            onClose={onClose}
            title="GROUP BATCH PLANNER"
            subtitle="Scale cocktails with ice dilution for a group or based on friends' taste."
            maxWidthClass="max-w-2xl"
        >
            <div className="space-y-5">
                {/* Mode Switcher */}
                <div className="grid grid-cols-2 p-1 rounded-xl bg-[#0c0c0f] border border-white/[0.08]">
                    <button
                        type="button"
                        onClick={() => setMode('Random')}
                        className={`min-h-[40px] rounded-lg text-xs font-bold flex items-center justify-center gap-1.5 dose-press ${
                            mode === 'Random' ? 'bg-red-600 text-white' : 'text-zinc-400 hover:text-zinc-200'
                        }`}
                    >
                        <Sparkles className="w-3.5 h-3.5" aria-hidden="true" />
                        <span>Generic Group</span>
                    </button>
                    <button
                        type="button"
                        onClick={() => setMode('Friends')}
                        className={`min-h-[40px] rounded-lg text-xs font-bold flex items-center justify-center gap-1.5 dose-press ${
                            mode === 'Friends' ? 'bg-red-600 text-white' : 'text-zinc-400 hover:text-zinc-200'
                        }`}
                    >
                        <Users className="w-3.5 h-3.5" aria-hidden="true" />
                        <span>Friends Taste</span>
                    </button>
                </div>

                {/* Headcount & Cabinet Toggle */}
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div className="p-3.5 rounded-xl bg-[#0c0c0f] border border-white/[0.08] space-y-1.5">
                        <div className="flex items-center justify-between text-xs font-bold text-zinc-300">
                            <span>Group Size</span>
                            <span className="tabular-nums text-white">{headcount} servings</span>
                        </div>
                        <input
                            type="range"
                            min={2}
                            max={30}
                            value={headcount}
                            onChange={(e) => setHeadcount(Number(e.target.value))}
                            className="w-full accent-red-600"
                        />
                    </div>

                    <label className="p-3.5 rounded-xl bg-[#0c0c0f] border border-white/[0.08] flex items-center justify-between gap-3 cursor-pointer select-none">
                        <span className="text-xs font-bold text-zinc-200">
                            Only makeable with my Cabinet
                        </span>
                        <input
                            type="checkbox"
                            checked={useMyCabinetOnly}
                            onChange={(e) => setUseMyCabinetOnly(e.target.checked)}
                            className="accent-red-600 w-4 h-4 rounded"
                        />
                    </label>
                </div>

                {/* Friends Multi-Select */}
                {mode === 'Friends' && (
                    <div className="rounded-xl bg-[#0c0c0f] border border-white/[0.08] p-3.5 space-y-2.5">
                        <div className="text-xs font-bold text-zinc-300">
                            Select Friends ({selectedFriendIds.size} selected)
                        </div>
                        {friends.length === 0 ? (
                            <p className="text-xs text-zinc-500">
                                Add accepted friends first to unlock group taste recommendations.
                            </p>
                        ) : (
                            <div className="flex flex-wrap gap-2">
                                {friends.map((f) => {
                                    const active = selectedFriendIds.has(f.userId);
                                    return (
                                        <button
                                            key={f.userId}
                                            type="button"
                                            onClick={() =>
                                                setSelectedFriendIds((prev) => {
                                                    const next = new Set(prev);
                                                    if (next.has(f.userId)) next.delete(f.userId);
                                                    else next.add(f.userId);
                                                    return next;
                                                })
                                            }
                                            className={`min-h-[34px] px-3 rounded-full text-xs font-bold border dose-press ${
                                                active
                                                    ? 'bg-red-600/20 border-red-500/50 text-red-200'
                                                    : 'bg-[#111114] border-white/10 text-zinc-400 hover:text-zinc-200'
                                            }`}
                                        >
                                            {f.username}
                                        </button>
                                    );
                                })}
                            </div>
                        )}
                        <p className="text-[11px] text-zinc-500">
                            Analyzes aggregate group preferences from recent pours without exposing individual friend logs.
                        </p>
                    </div>
                )}

                {errorMsg && (
                    <div className="rounded-xl px-3.5 py-2.5 text-xs font-semibold bg-red-500/10 border border-red-500/30 text-red-300">
                        {errorMsg}
                    </div>
                )}

                <button
                    type="button"
                    disabled={
                        recommendMutation.isPending ||
                        (mode === 'Friends' && selectedFriendIds.size === 0)
                    }
                    onClick={() => recommendMutation.mutate()}
                    className="w-full min-h-[44px] rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-50 text-xs font-extrabold text-white dose-press"
                >
                    {recommendMutation.isPending ? 'Calculating Batch...' : 'Generate Batch Plan'}
                </button>

                {/* Results */}
                {result && (
                    <div className="space-y-4 pt-2 border-t border-white/[0.08]">
                        {result.groupTasteHighlights.length > 0 && (
                            <div className="flex flex-wrap gap-1.5">
                                {result.groupTasteHighlights.map((h) => (
                                    <span
                                        key={h}
                                        className="text-[11px] font-semibold px-2.5 py-1 rounded-full bg-[#0c0c0f] border border-white/10 text-zinc-300"
                                    >
                                        {h}
                                    </span>
                                ))}
                            </div>
                        )}

                        {result.recommendations.length === 0 ? (
                            <div className="p-6 text-center text-xs text-zinc-400">
                                No matching cocktails found for your current filters.
                            </div>
                        ) : (
                            <div className="space-y-3">
                                {result.recommendations.map((rec) => (
                                    <div
                                        key={rec.drinkId}
                                        className="rounded-2xl bg-[#0c0c0f] border border-white/[0.08] p-4 space-y-3"
                                    >
                                        <div className="flex items-start justify-between gap-2">
                                            <div>
                                                <h3 className="font-display text-2xl font-extrabold text-white leading-none">
                                                    {rec.name.toUpperCase()}
                                                </h3>
                                                <div className="text-xs text-zinc-400 mt-1 tabular-nums">
                                                    {rec.servings}× servings · {rec.cachedAbv.toFixed(1)}% ABV · {rec.preparationStyle}
                                                </div>
                                            </div>
                                            <span className="text-xs font-extrabold px-2.5 py-1 rounded-full bg-red-600/15 border border-red-500/35 text-red-300 tabular-nums shrink-0">
                                                Total {formatVolume(rec.totalBatchVolumeCl, preferredUnit)}
                                            </span>
                                        </div>

                                        <div className="flex flex-wrap gap-1.5">
                                            {rec.matchReasons.map((r) => (
                                                <span
                                                    key={r}
                                                    className="text-[11px] text-amber-300/90 bg-amber-500/10 border border-amber-500/25 px-2 py-0.5 rounded-full"
                                                >
                                                    {r}
                                                </span>
                                            ))}
                                        </div>

                                        <div className="grid grid-cols-1 sm:grid-cols-2 gap-1.5 text-xs">
                                            {rec.scaledIngredients.map((ing, idx) => (
                                                <div
                                                    key={`${ing.name}-${idx}`}
                                                    className="flex items-center justify-between px-3 py-1.5 rounded-lg bg-[#111114] border border-white/[0.06]"
                                                >
                                                    <span className="text-zinc-300 truncate">{ing.name}</span>
                                                    <span className="font-bold text-white tabular-nums shrink-0 ml-2">
                                                        {ing.batchTotalCl > 0
                                                            ? formatVolume(ing.batchTotalCl, preferredUnit)
                                                            : ing.displayUnitNote || 'Garnish'}
                                                    </span>
                                                </div>
                                            ))}
                                            {rec.dilutionWaterCl > 0 && (
                                                <div className="flex items-center justify-between px-3 py-1.5 rounded-lg bg-sky-950/35 border border-sky-500/30">
                                                    <span className="text-sky-200 inline-flex items-center gap-1">
                                                        <Droplets className="w-3.5 h-3.5 text-sky-400" aria-hidden="true" />
                                                        Chilled Dilution Water
                                                    </span>
                                                    <span className="font-bold text-sky-300 tabular-nums shrink-0 ml-2">
                                                        {formatVolume(rec.dilutionWaterCl, preferredUnit)}
                                                    </span>
                                                </div>
                                            )}
                                        </div>
                                    </div>
                                ))}
                            </div>
                        )}
                    </div>
                )}
            </div>
        </ModalShell>
    );
};
