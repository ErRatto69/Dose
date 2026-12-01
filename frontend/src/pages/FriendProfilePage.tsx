import React from 'react';
import { Link, useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import {
    ArrowLeft,
    Award,
    CheckCircle2,
    Lock,
    MessageSquare,
    Star,
    Stamp,
} from 'lucide-react';
import { friendsApi } from '@/api/friends.api';
import { queryKeys } from '@/api/queryKeys';
import { MonthlyBadgeChip } from '@/components/gamification/MonthlyBadgeChip';

export const FriendProfilePage: React.FC = () => {
    const { userId } = useParams<{ userId: string }>();

    const { data: profile, isLoading, isError } = useQuery({
        queryKey: queryKeys.friends.profile(userId ?? ''),
        queryFn: () => friendsApi.getFriendProfile(userId ?? ''),
        enabled: !!userId,
    });

    if (isLoading) {
        return (
            <div className="p-10 text-center text-xs text-zinc-400">
                Loading friend profile...
            </div>
        );
    }

    if (isError || !profile) {
        return (
            <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-8 text-center space-y-3">
                <p className="text-sm font-bold text-white">Profile unavailable</p>
                <p className="text-xs text-zinc-400">
                    You can only view profiles of accepted friends.
                </p>
                <Link
                    to="/friends"
                    className="inline-flex items-center gap-2 min-h-[40px] px-4 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white"
                >
                    <ArrowLeft className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>Back to Friends</span>
                </Link>
            </div>
        );
    }

    return (
        <div className="space-y-8">
            <div className="flex items-center gap-3">
                <Link
                    to="/friends"
                    className="min-h-[40px] px-3.5 rounded-full bg-[#111114] hover:bg-[#18181d] border border-white/10 text-xs font-bold text-zinc-300 inline-flex items-center gap-1.5 dose-press"
                >
                    <ArrowLeft className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>Friends</span>
                </Link>
            </div>

            {/* Identity Strip */}
            <section className="rounded-2xl bg-[#111114] border border-white/[0.08] p-5 sm:p-6 flex flex-col sm:flex-row sm:items-center justify-between gap-4">
                <div className="flex items-center gap-4">
                    <div className="w-14 h-14 rounded-2xl bg-[#0c0c0f] border border-red-600/45 flex items-center justify-center font-display text-2xl font-extrabold text-red-400 shrink-0">
                        {profile.username.charAt(0).toUpperCase()}
                    </div>
                    <div>
                        <h1 className="font-display text-3xl font-extrabold tracking-wide text-white leading-none">
                            {profile.username.toUpperCase()}
                        </h1>
                        <p className="text-xs text-zinc-400 mt-1.5">
                            Member since {new Date(profile.memberSinceUtc).toLocaleDateString()} · Friends since{' '}
                            {new Date(profile.friendsSinceUtc).toLocaleDateString()}
                        </p>
                    </div>
                </div>
                <div className="flex items-center gap-2.5">
                    <div className="px-3.5 py-2 rounded-xl bg-[#0c0c0f] border border-white/[0.08] text-center">
                        <div className="text-base font-extrabold text-white tabular-nums">
                            {profile.passport.unlockedCount}/{profile.passport.totalCount}
                        </div>
                        <div className="text-[11px] text-zinc-400 font-semibold">Stamps</div>
                    </div>
                    <div className="px-3.5 py-2 rounded-xl bg-[#0c0c0f] border border-white/[0.08] text-center">
                        <div className="text-base font-extrabold text-white tabular-nums">
                            {profile.totalReviewsCount}
                        </div>
                        <div className="text-[11px] text-zinc-400 font-semibold">Reviews</div>
                    </div>
                </div>
            </section>

            {/* Monthly Badges */}
            <section className="rounded-2xl bg-[#111114] border border-white/[0.08] p-5 space-y-3">
                <div className="flex items-center gap-2">
                    <Award className="w-4 h-4 text-red-400" aria-hidden="true" />
                    <h2 className="text-sm font-bold text-white">This Month&apos;s Badges</h2>
                </div>
                {profile.earnedMonthlyBadges.length === 0 ? (
                    <p className="text-xs text-zinc-500">No monthly badges earned yet this month.</p>
                ) : (
                    <div className="flex flex-wrap gap-2">
                        {profile.earnedMonthlyBadges.map((badge) => (
                            <MonthlyBadgeChip key={badge.key} badge={badge} />
                        ))}
                    </div>
                )}
            </section>

            {/* Cocktail Passport */}
            <section className="rounded-2xl bg-[#111114] border border-white/[0.08] p-5 space-y-4">
                <div className="flex items-center justify-between">
                    <div className="flex items-center gap-2">
                        <Stamp className="w-4 h-4 text-red-400" aria-hidden="true" />
                        <h2 className="text-sm font-bold text-white">Cocktail Passport</h2>
                    </div>
                    <span className="text-xs font-bold text-zinc-400 tabular-nums">
                        {profile.passport.unlockedCount} of {profile.passport.totalCount} unlocked
                    </span>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3">
                    {profile.passport.achievements.map((item) => (
                        <div
                            key={item.key}
                            className={`rounded-xl p-4 border ${
                                item.isUnlocked
                                    ? 'bg-[#18181d] border-emerald-500/35'
                                    : 'bg-[#0c0c0f] border-white/[0.06] opacity-75'
                            }`}
                        >
                            <div className="flex items-start justify-between gap-2">
                                <div>
                                    <div className="text-sm font-bold text-white">{item.title}</div>
                                    <div className="text-xs text-zinc-400 mt-0.5">{item.subtitle}</div>
                                </div>
                                {item.isUnlocked ? (
                                    <CheckCircle2 className="w-4 h-4 text-emerald-400 shrink-0" aria-hidden="true" />
                                ) : (
                                    <Lock className="w-4 h-4 text-zinc-600 shrink-0" aria-hidden="true" />
                                )}
                            </div>
                            <div className="mt-3 flex items-center justify-between text-[11px] text-zinc-400 tabular-nums">
                                <span>{item.category}</span>
                                <span>
                                    {item.currentProgress}/{item.targetProgress}
                                </span>
                            </div>
                        </div>
                    ))}
                </div>
            </section>

            {/* Recent Tasting Reviews */}
            <section className="rounded-2xl bg-[#111114] border border-white/[0.08] overflow-hidden">
                <div className="px-5 py-3.5 border-b border-white/[0.08] flex items-center gap-2">
                    <MessageSquare className="w-4 h-4 text-red-400" aria-hidden="true" />
                    <h2 className="text-sm font-bold text-white">Recent Tasting Notes</h2>
                </div>
                {profile.recentReviews.length === 0 ? (
                    <div className="p-8 text-center text-xs text-zinc-500">
                        No public tasting reviews yet.
                    </div>
                ) : (
                    <div className="divide-y divide-white/[0.06]">
                        {profile.recentReviews.map((review) => (
                            <div key={review.reviewId} className="px-5 py-3.5 space-y-1">
                                <div className="flex items-center justify-between gap-2">
                                    <span className="text-sm font-bold text-white">
                                        {review.drinkName}
                                    </span>
                                    <div className="flex items-center gap-1 text-amber-400 text-xs font-bold tabular-nums">
                                        <Star className="w-3.5 h-3.5 fill-amber-400" aria-hidden="true" />
                                        <span>{review.rating}/5</span>
                                    </div>
                                </div>
                                {review.comment && (
                                    <p className="text-xs text-zinc-300 leading-relaxed">
                                        {review.comment}
                                    </p>
                                )}
                                <div className="text-[11px] text-zinc-500">
                                    {new Date(review.createdAt).toLocaleDateString()}
                                </div>
                            </div>
                        ))}
                    </div>
                )}
            </section>
        </div>
    );
};
