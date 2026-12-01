import React, { useState } from 'react';
import { Dices, Eye, Plus, Sparkles } from 'lucide-react';
import { drinksApi } from '@/api/drinks.api';
import { ModalShell } from '@/components/common/ModalShell';
import { DrinkThumbnail } from '@/components/drink/DrinkThumbnail';
import { usePreferencesStore } from '@/store/usePreferencesStore';
import { formatVolume } from '@/utils/units';
import type { DrinkCatalogItem, RouletteStrengthTier } from '@/types';

interface SpeakeasyRouletteModalProps {
    isOpen: boolean;
    onClose: () => void;
    defaultCabinetOnly?: boolean;
    onSelectDrink: (drinkId: string, action: 'view' | 'pour') => void;
}

const STRENGTH_TIERS: RouletteStrengthTier[] = ['All', 'Light', 'Medium', 'Strong'];

export const SpeakeasyRouletteModal: React.FC<SpeakeasyRouletteModalProps> = ({
    isOpen,
    onClose,
    defaultCabinetOnly = false,
    onSelectDrink,
}) => {
    const preferredUnit = usePreferencesStore((s) => s.preferredUnit);
    const [cabinetOnly, setCabinetOnly] = useState(defaultCabinetOnly);
    const [strengthTier, setStrengthTier] = useState<RouletteStrengthTier>('All');
    const [isSpinning, setIsSpinning] = useState(false);
    const [displayedDrink, setDisplayedDrink] = useState<DrinkCatalogItem | null>(null);
    const [winner, setWinner] = useState<DrinkCatalogItem | null>(null);
    const [recentIds, setRecentIds] = useState<string[]>([]);
    const [emptyMessage, setEmptyMessage] = useState<string | null>(null);

    const handleSpin = async () => {
        setIsSpinning(true);
        setEmptyMessage(null);
        setWinner(null);

        try {
            const res = await drinksApi.getRoulette({
                cabinetOnly,
                strengthTier,
                excludeIds: recentIds.slice(-5),
            });

            if (!res.winner) {
                setDisplayedDrink(null);
                setIsSpinning(false);
                setEmptyMessage(
                    cabinetOnly
                        ? 'No 100% makeable cocktails match this strength tier in your Cabinet.'
                        : 'No cocktails matched this strength tier.'
                );
                return;
            }

            const reducedMotion =
                typeof window !== 'undefined' &&
                window.matchMedia('(prefers-reduced-motion: reduce)').matches;

            if (reducedMotion || res.reelCandidates.length <= 1) {
                setDisplayedDrink(res.winner);
                setWinner(res.winner);
                setRecentIds((prev) => [...prev, res.winner!.id]);
                setIsSpinning(false);
                return;
            }

            let tick = 0;
            const totalTicks = 12;
            const interval = window.setInterval(() => {
                const candidate = res.reelCandidates[tick % res.reelCandidates.length];
                setDisplayedDrink(candidate);
                tick++;
                if (tick >= totalTicks) {
                    window.clearInterval(interval);
                    setDisplayedDrink(res.winner);
                    setWinner(res.winner);
                    setRecentIds((prev) => [...prev, res.winner!.id]);
                    setIsSpinning(false);
                }
            }, 90);
        } catch {
            setIsSpinning(false);
            setEmptyMessage('Could not spin the roulette. Try again.');
        }
    };

    return (
        <ModalShell
            isOpen={isOpen}
            onClose={onClose}
            title="SPEAKEASY ROULETTE"
            subtitle="Let the house pick your next pour."
            maxWidthClass="sm:max-w-md"
        >
            <div className="p-5 space-y-5">
                {/* Filters */}
                <div className="space-y-3">
                    <div className="grid grid-cols-4 gap-1.5 p-1 rounded-xl bg-[#0c0c0f] border border-white/[0.08]">
                        {STRENGTH_TIERS.map((tier) => (
                            <button
                                key={tier}
                                type="button"
                                onClick={() => setStrengthTier(tier)}
                                className={`min-h-[36px] rounded-lg text-xs font-bold dose-press ${
                                    strengthTier === tier
                                        ? 'bg-red-600 text-white'
                                        : 'text-zinc-400 hover:text-zinc-200'
                                }`}
                            >
                                {tier}
                            </button>
                        ))}
                    </div>

                    <label className="flex items-center justify-between gap-3 p-3 rounded-xl bg-[#0c0c0f] border border-white/[0.08] cursor-pointer select-none">
                        <span className="text-xs font-bold text-zinc-200">
                            Only drinks I can make from my Cabinet
                        </span>
                        <input
                            type="checkbox"
                            checked={cabinetOnly}
                            onChange={(e) => setCabinetOnly(e.target.checked)}
                            className="accent-red-600 w-4 h-4 rounded"
                        />
                    </label>
                </div>

                {/* Slot Stage */}
                <div className="rounded-2xl bg-[#0c0c0f] border border-white/[0.1] p-5 min-h-[168px] flex flex-col items-center justify-center text-center">
                    {displayedDrink ? (
                        <div className="flex flex-col items-center gap-3 w-full">
                            <DrinkThumbnail
                                alt={displayedDrink.name}
                                imageUrl={displayedDrink.imageUrl}
                                sizeClass="w-20 h-20 rounded-2xl"
                            />
                            <div className="min-w-0 w-full">
                                <h3 className="font-display text-2xl font-extrabold text-white truncate">
                                    {displayedDrink.name.toUpperCase()}
                                </h3>
                                <div className="text-xs text-zinc-400 tabular-nums mt-0.5">
                                    {displayedDrink.abvPercent.toFixed(1)}% ABV ·{' '}
                                    {formatVolume(displayedDrink.totalVolumeCl, preferredUnit)}
                                </div>
                            </div>
                        </div>
                    ) : emptyMessage ? (
                        <p className="text-xs font-semibold text-amber-300">{emptyMessage}</p>
                    ) : (
                        <div className="space-y-2">
                            <Sparkles className="w-8 h-8 text-red-400 mx-auto" aria-hidden="true" />
                            <p className="text-xs text-zinc-400">
                                Pick your strength tier and spin for a surprise cocktail.
                            </p>
                        </div>
                    )}
                </div>

                {/* Actions */}
                <button
                    type="button"
                    disabled={isSpinning}
                    onClick={handleSpin}
                    className="w-full min-h-[44px] rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-60 text-xs font-extrabold text-white inline-flex items-center justify-center gap-2 dose-press"
                >
                    <Dices className={`w-4 h-4 ${isSpinning ? 'animate-spin' : ''}`} aria-hidden="true" />
                    <span>{isSpinning ? 'Spinning...' : winner ? 'Spin Again' : 'Surprise Me'}</span>
                </button>

                {winner && !isSpinning && (
                    <div className="grid grid-cols-2 gap-2.5">
                        <button
                            type="button"
                            onClick={() => {
                                onClose();
                                onSelectDrink(winner.id, 'view');
                            }}
                            className="min-h-[40px] rounded-xl bg-[#18181d] hover:bg-white/[0.08] border border-white/10 text-xs font-bold text-zinc-200 inline-flex items-center justify-center gap-1.5 dose-press"
                        >
                            <Eye className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>View Recipe</span>
                        </button>
                        <button
                            type="button"
                            onClick={() => {
                                onClose();
                                onSelectDrink(winner.id, 'pour');
                            }}
                            className="min-h-[40px] rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white inline-flex items-center justify-center gap-1.5 dose-press"
                        >
                            <Plus className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Pour</span>
                        </button>
                    </div>
                )}
            </div>
        </ModalShell>
    );
};
