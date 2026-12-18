import React, { Suspense, lazy, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
    Calendar,
    Check,
    ChevronRight,
    Clock,
    Crown,
    Plus,
    ScanLine,
    ShieldCheck,
    Sparkles,
    Users,
    Wine,
    X,
} from 'lucide-react';
import { partiesApi } from '@/api/parties.api';
import { queryKeys } from '@/api/queryKeys';
import { ModalShell } from '@/components/common/ModalShell';
import type { PartySummary } from '@/types';

const QrCodeScannerModal = lazy(() =>
    import('@/components/friends/QrCodeScannerModal').then((m) => ({
        default: m.QrCodeScannerModal,
    }))
);

function extractPartyCode(raw: string): string {
    const trimmed = raw.trim();
    const match = trimmed.match(/dose:\/\/party\/([A-Za-z0-9-]+)/i);
    if (match?.[1]) return match[1];
    try {
        const url = new URL(trimmed);
        const param = url.searchParams.get('inviteCode');
        if (param) return param;
    } catch {
        // Not a URL
    }
    return trimmed;
}

const CLOSED_PARTIES_WINDOW_MS = 7 * 24 * 60 * 60 * 1000;

const closedPartyDateFormatter = new Intl.DateTimeFormat('en-US', {
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
});

function parsePartyTimestamp(value?: string | null): number | null {
    if (!value) return null;
    const timestamp = Date.parse(value);
    return Number.isFinite(timestamp) ? timestamp : null;
}

function formatClosedPartyDate(value?: string | null): string | null {
    const timestamp = parsePartyTimestamp(value);
    if (timestamp === null) return null;
    return closedPartyDateFormatter.format(new Date(timestamp));
}

export const PartiesHubPage: React.FC = () => {
    const navigate = useNavigate();
    const queryClient = useQueryClient();

    const [inviteCodeInput, setInviteCodeInput] = useState('');
    const [shareSafetyOnJoin, setShareSafetyOnJoin] = useState(true);
    const [joinError, setJoinError] = useState<string | null>(null);
    const [isScannerOpen, setIsScannerOpen] = useState(false);

    // Create Party Modal
    const [isCreateOpen, setIsCreateOpen] = useState(false);
    const [partyName, setPartyName] = useState('');
    const [partyDescription, setPartyDescription] = useState('');
    const [isScheduled, setIsScheduled] = useState(false);
    const [scheduledLocal, setScheduledLocal] = useState('');
    const [maxParticipants, setMaxParticipants] = useState('30');
    const [createError, setCreateError] = useState<string | null>(null);

    const [mountNowMs] = useState(() => Date.now());

    const { data: parties = [], isLoading, dataUpdatedAt } = useQuery({
        queryKey: queryKeys.parties.list(),
        queryFn: partiesApi.getParties,
    });

    const joinMutation = useMutation({
        mutationFn: ({ code, shareSafety }: { code: string; shareSafety: boolean }) =>
            partiesApi.joinByCode(code, shareSafety),
        onSuccess: (res) => {
            setInviteCodeInput('');
            setJoinError(null);
            queryClient.invalidateQueries({ queryKey: queryKeys.parties.all() });
            navigate(`/parties/${res.partyId}`);
        },
        onError: (err: unknown) => {
            const msg =
                (err as { response?: { data?: { detail?: string } } })?.response?.data?.detail ??
                'Could not join party. Check the invite code and try again.';
            setJoinError(msg);
        },
    });

    const respondMutation = useMutation({
        mutationFn: ({ partyId, accept }: { partyId: string; accept: boolean }) =>
            partiesApi.respondInvite(partyId, accept, shareSafetyOnJoin),
        onSuccess: (_, vars) => {
            queryClient.invalidateQueries({ queryKey: queryKeys.parties.all() });
            if (vars.accept) {
                navigate(`/parties/${vars.partyId}`);
            }
        },
    });

    const createMutation = useMutation({
        mutationFn: partiesApi.createParty,
        onSuccess: (created) => {
            setIsCreateOpen(false);
            setPartyName('');
            setPartyDescription('');
            setIsScheduled(false);
            setScheduledLocal('');
            setCreateError(null);
            queryClient.invalidateQueries({ queryKey: queryKeys.parties.all() });
            navigate(`/parties/${created.id}`);
        },
        onError: (err: unknown) => {
            const msg =
                (err as { response?: { data?: { detail?: string } } })?.response?.data?.detail ??
                'Failed to create party.';
            setCreateError(msg);
        },
    });

    const handleJoinSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        if (!inviteCodeInput.trim()) return;
        setJoinError(null);
        joinMutation.mutate({ code: inviteCodeInput.trim(), shareSafety: shareSafetyOnJoin });
    };

    const handleQrScan = (rawText: string) => {
        const extracted = extractPartyCode(rawText);
        setInviteCodeInput(extracted);
        setJoinError(null);
        joinMutation.mutate({ code: extracted, shareSafety: shareSafetyOnJoin });
    };

    const handleCreateSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        if (!partyName.trim()) return;
        setCreateError(null);
        createMutation.mutate({
            name: partyName.trim(),
            description: partyDescription.trim() || undefined,
            scheduledStartUtc: isScheduled && scheduledLocal ? new Date(scheduledLocal).toISOString() : null,
            maxParticipants: Number(maxParticipants) || 30,
        });
    };

    const referenceNowMs = dataUpdatedAt > 0 ? dataUpdatedAt : mountNowMs;
    const sevenDaysAgoMs = referenceNowMs - CLOSED_PARTIES_WINDOW_MS;
    const invited = parties.filter((p) => p.myStatus === 'Invited' && p.status !== 'Closed');
    const active = parties.filter((p) => p.myStatus === 'Joined' && p.status === 'Active');
    const scheduled = parties.filter((p) => p.myStatus === 'Joined' && p.status === 'Scheduled');
    const closed = parties.filter((p) => {
        if (p.myStatus !== 'Joined' || p.status !== 'Closed') return false;
        const closedAtMs = parsePartyTimestamp(p.closedAtUtc ?? p.lastActivityAtUtc);
        return closedAtMs !== null && closedAtMs >= sevenDaysAgoMs;
    });

    const renderPartyCard = (party: PartySummary) => {
        const closedDateLabel =
            party.status === 'Closed'
                ? formatClosedPartyDate(party.closedAtUtc ?? party.lastActivityAtUtc)
                : null;

        return (
            <Link
                key={party.id}
                to={`/parties/${party.id}`}
                className="block rounded-2xl bg-[#111114] hover:bg-[#18181d] border border-white/[0.08] p-5 transition-colors group"
            >
                <div className="flex items-start justify-between gap-3">
                    <div className="min-w-0 space-y-1">
                        <div className="flex items-center gap-2 flex-wrap">
                            <h3 className="font-display text-2xl font-extrabold tracking-wide text-white group-hover:text-red-300 transition-colors truncate">
                                {party.name.toUpperCase()}
                            </h3>
                            <span
                                className={`text-[11px] font-bold px-2 py-0.5 rounded-full border ${
                                    party.status === 'Active'
                                        ? 'bg-emerald-500/15 border-emerald-500/35 text-emerald-300'
                                        : party.status === 'Scheduled'
                                          ? 'bg-amber-500/15 border-amber-500/35 text-amber-300'
                                          : 'bg-zinc-800 border-white/10 text-zinc-400'
                                }`}
                            >
                                {party.status}
                            </span>
                            {party.myRole !== 'Guest' && (
                                <span className="text-[11px] font-bold px-2 py-0.5 rounded-full bg-red-600/15 border border-red-500/35 text-red-300 inline-flex items-center gap-1">
                                    {party.myRole === 'Host' && <Crown className="w-3 h-3" aria-hidden="true" />}
                                    {party.myRole}
                                </span>
                            )}
                        </div>
                        {party.description && (
                            <p className="text-xs text-zinc-400 line-clamp-2">{party.description}</p>
                        )}
                    </div>
                    <ChevronRight className="w-5 h-5 text-zinc-500 group-hover:text-white shrink-0 mt-1" aria-hidden="true" />
                </div>

                <div className="mt-4 pt-3 border-t border-white/[0.06] flex flex-wrap items-center justify-between gap-x-3 gap-y-1.5 text-xs text-zinc-400">
                    <span className="truncate">Hosted by {party.hostUsername}</span>
                    <div className="flex items-center gap-3 tabular-nums shrink-0">
                        {party.status === 'Scheduled' && party.scheduledStartUtc && (
                            <span className="inline-flex items-center gap-1 text-amber-300">
                                <Calendar className="w-3.5 h-3.5 shrink-0" aria-hidden="true" />
                                {new Date(party.scheduledStartUtc).toLocaleString([], {
                                    month: 'short',
                                    day: 'numeric',
                                    hour: '2-digit',
                                    minute: '2-digit',
                                })}
                            </span>
                        )}
                        {closedDateLabel && (
                            <span className="inline-flex items-center gap-1 text-zinc-400 tabular-nums">
                                <Clock className="w-3.5 h-3.5 shrink-0" aria-hidden="true" />
                                <span>
                                    <span className="sr-only">Closed </span>
                                    {closedDateLabel}
                                </span>
                            </span>
                        )}
                        <span className="inline-flex items-center gap-1">
                            <Users className="w-3.5 h-3.5 shrink-0" aria-hidden="true" />
                            {party.joinedParticipantsCount}/{party.maxParticipants}
                        </span>
                    </div>
                </div>
            </Link>
        );
    };

    return (
        <div className="space-y-8">
            <header className="flex flex-col sm:flex-row sm:items-end sm:justify-between gap-4 border-b border-white/[0.08] pb-5">
                <div>
                    <h1 className="font-display text-3xl sm:text-4xl font-extrabold tracking-wide text-white leading-none">
                        PARTY MODE
                    </h1>
                    <p className="text-sm text-zinc-400 mt-1.5">
                        Host a live bar, curate Tonight&apos;s Menu, and invite friends.
                    </p>
                </div>
                <button
                    type="button"
                    onClick={() => setIsCreateOpen(true)}
                    className="min-h-[44px] px-5 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white inline-flex items-center justify-center gap-2 self-start sm:self-auto dose-press"
                >
                    <Plus className="w-4 h-4" aria-hidden="true" />
                    <span>Host a Party</span>
                </button>
            </header>

            {/* Join by Invite Code / QR */}
            <section className="rounded-2xl bg-[#111114] border border-white/[0.08] p-5 space-y-4">
                <div className="flex items-center justify-between gap-3">
                    <div>
                        <h2 className="text-base font-bold text-white">Join a Party</h2>
                        <p className="text-xs text-zinc-400">
                            Enter an invite code or scan the host&apos;s party QR code.
                        </p>
                    </div>
                </div>

                <form onSubmit={handleJoinSubmit} className="flex flex-col sm:flex-row gap-2.5">
                    <input
                        type="text"
                        value={inviteCodeInput}
                        onChange={(e) => setInviteCodeInput(e.target.value.toUpperCase())}
                        placeholder="e.g. 9P2X-4K7M-1R"
                        aria-label="Party invite code"
                        className="flex-1 min-h-[44px] px-3.5 rounded-xl bg-[#0c0c0f] border border-white/10 text-base sm:text-sm font-mono tracking-wider text-white placeholder:text-zinc-500 focus:outline-none focus:border-red-500/60"
                    />
                    <div className="flex items-center gap-2">
                        <button
                            type="button"
                            onClick={() => setIsScannerOpen(true)}
                            className="min-h-[44px] px-4 rounded-xl bg-[#18181d] hover:bg-white/[0.08] border border-white/10 text-xs font-bold text-zinc-200 flex items-center justify-center gap-2 dose-press"
                        >
                            <ScanLine className="w-4 h-4 text-red-400" aria-hidden="true" />
                            <span>Scan QR</span>
                        </button>
                        <button
                            type="submit"
                            disabled={joinMutation.isPending || !inviteCodeInput.trim()}
                            className="min-h-[44px] px-5 rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-50 text-xs font-extrabold text-white dose-press"
                        >
                            {joinMutation.isPending ? 'Joining...' : 'Join Party'}
                        </button>
                    </div>
                </form>

                <label className="flex items-start gap-2.5 cursor-pointer select-none pt-1">
                    <input
                        type="checkbox"
                        checked={shareSafetyOnJoin}
                        onChange={(e) => setShareSafetyOnJoin(e.target.checked)}
                        className="mt-0.5 accent-red-600 w-4 h-4 rounded"
                    />
                    <span className="text-xs text-zinc-300 leading-relaxed">
                        <ShieldCheck className="w-3.5 h-3.5 text-emerald-400 inline mr-1 -mt-0.5" aria-hidden="true" />
                        Share my traffic-light safety status (never exact BAC or biometrics) with Party Bartenders.
                    </span>
                </label>

                {joinError && (
                    <div className="rounded-xl px-3.5 py-2.5 text-xs font-semibold bg-red-500/10 border border-red-500/30 text-red-300">
                        {joinError}
                    </div>
                )}
            </section>

            {/* Pending Invitations */}
            {invited.length > 0 && (
                <section className="space-y-3">
                    <h2 className="text-sm font-bold text-white flex items-center gap-2">
                        <Sparkles className="w-4 h-4 text-red-400" aria-hidden="true" />
                        <span>Party Invitations ({invited.length})</span>
                    </h2>
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                        {invited.map((party) => (
                            <div
                                key={party.id}
                                className="rounded-2xl bg-[#111114] border border-red-500/30 p-5 flex items-center justify-between gap-3"
                            >
                                <div className="min-w-0">
                                    <div className="font-display text-xl font-extrabold text-white truncate">
                                        {party.name.toUpperCase()}
                                    </div>
                                    <div className="text-xs text-zinc-400 mt-0.5">
                                        Invited by {party.hostUsername} · {party.status}
                                    </div>
                                </div>
                                <div className="flex items-center gap-2 shrink-0">
                                    <button
                                        type="button"
                                        onClick={() => respondMutation.mutate({ partyId: party.id, accept: false })}
                                        aria-label={`Decline ${party.name}`}
                                        className="w-10 h-10 rounded-xl bg-[#0c0c0f] border border-white/10 text-zinc-400 hover:text-white flex items-center justify-center dose-press"
                                    >
                                        <X className="w-4 h-4" aria-hidden="true" />
                                    </button>
                                    <button
                                        type="button"
                                        onClick={() => respondMutation.mutate({ partyId: party.id, accept: true })}
                                        className="min-h-[40px] px-4 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white flex items-center gap-1.5 dose-press"
                                    >
                                        <Check className="w-3.5 h-3.5" aria-hidden="true" />
                                        <span>Join</span>
                                    </button>
                                </div>
                            </div>
                        ))}
                    </div>
                </section>
            )}

            {/* Active Parties */}
            {isLoading ? (
                <div className="p-10 text-center text-xs text-zinc-400">Loading parties...</div>
            ) : (
                <>
                    {active.length > 0 && (
                        <section className="space-y-3">
                            <h2 className="text-sm font-bold text-white flex items-center gap-2">
                                <Wine className="w-4 h-4 text-emerald-400" aria-hidden="true" />
                                <span>Live Now</span>
                            </h2>
                            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                                {active.map(renderPartyCard)}
                            </div>
                        </section>
                    )}

                    {scheduled.length > 0 && (
                        <section className="space-y-3">
                            <h2 className="text-sm font-bold text-white flex items-center gap-2">
                                <Clock className="w-4 h-4 text-amber-400" aria-hidden="true" />
                                <span>Scheduled</span>
                            </h2>
                            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                                {scheduled.map(renderPartyCard)}
                            </div>
                        </section>
                    )}

                    {active.length === 0 && scheduled.length === 0 && invited.length === 0 && (
                        <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-10 text-center space-y-2">
                            <Wine className="w-8 h-8 text-zinc-600 mx-auto" aria-hidden="true" />
                            <p className="text-sm font-bold text-zinc-300">No active parties</p>
                            <p className="text-xs text-zinc-500">
                                Host a new party or join one with an invite code above.
                            </p>
                        </div>
                    )}

                    {closed.length > 0 && (
                        <section className="space-y-3">
                            <h2 className="text-sm font-bold text-zinc-400">Past Parties (Last 7 Days)</h2>
                            <div className="grid grid-cols-1 md:grid-cols-2 gap-4 opacity-80">
                                {closed.map(renderPartyCard)}
                            </div>
                        </section>
                    )}
                </>
            )}

            {/* Create Party Modal */}
            <ModalShell
                isOpen={isCreateOpen}
                onClose={() => setIsCreateOpen(false)}
                title="HOST A PARTY"
                subtitle="Start a live bar now or schedule it for later."
                maxWidthClass="sm:max-w-md"
            >
                <form onSubmit={handleCreateSubmit} className="p-5 space-y-4">
                    <div className="space-y-1.5">
                        <label htmlFor="party-name" className="text-xs font-bold text-zinc-300 block">
                            Party Name
                        </label>
                        <input
                            id="party-name"
                            type="text"
                            required
                            maxLength={100}
                            value={partyName}
                            onChange={(e) => setPartyName(e.target.value)}
                            placeholder="Friday Rooftop Cocktails"
                            className="w-full min-h-[44px] px-3.5 rounded-xl bg-[#0c0c0f] border border-white/10 text-base sm:text-sm text-white placeholder:text-zinc-500 focus:outline-none focus:border-red-500/60"
                        />
                    </div>

                    <div className="space-y-1.5">
                        <label htmlFor="party-desc" className="text-xs font-bold text-zinc-300 block">
                            Notes (Optional)
                        </label>
                        <textarea
                            id="party-desc"
                            rows={2}
                            maxLength={400}
                            value={partyDescription}
                            onChange={(e) => setPartyDescription(e.target.value)}
                            placeholder="Dress code, house rules, or theme..."
                            className="w-full px-3.5 py-2.5 rounded-xl bg-[#0c0c0f] border border-white/10 text-base sm:text-sm text-white placeholder:text-zinc-500 focus:outline-none focus:border-red-500/60"
                        />
                    </div>

                    <div className="flex items-center justify-between gap-3 p-3 rounded-xl bg-[#0c0c0f] border border-white/[0.08]">
                        <span className="text-xs font-bold text-zinc-200">Schedule for later</span>
                        <input
                            type="checkbox"
                            checked={isScheduled}
                            onChange={(e) => setIsScheduled(e.target.checked)}
                            className="accent-red-600 w-4 h-4"
                        />
                    </div>

                    {isScheduled && (
                        <div className="space-y-1.5">
                            <label htmlFor="party-start" className="text-xs font-bold text-zinc-300 block">
                                Start Date & Time
                            </label>
                            <input
                                id="party-start"
                                type="datetime-local"
                                required
                                value={scheduledLocal}
                                onChange={(e) => setScheduledLocal(e.target.value)}
                                className="w-full min-h-[44px] px-3.5 rounded-xl bg-[#0c0c0f] border border-white/10 text-base sm:text-sm text-white focus:outline-none focus:border-red-500/60 [color-scheme:dark]"
                            />
                        </div>
                    )}

                    <div className="space-y-1.5">
                        <label htmlFor="party-max" className="text-xs font-bold text-zinc-300 block">
                            Max Guests
                        </label>
                        <input
                            id="party-max"
                            type="number"
                            min={2}
                            max={50}
                            value={maxParticipants}
                            onChange={(e) => setMaxParticipants(e.target.value)}
                            className="w-full min-h-[44px] px-3.5 rounded-xl bg-[#0c0c0f] border border-white/10 text-base sm:text-sm text-white tabular-nums focus:outline-none focus:border-red-500/60"
                        />
                    </div>

                    {createError && (
                        <div className="rounded-xl px-3.5 py-2.5 text-xs font-semibold bg-red-500/10 border border-red-500/30 text-red-300">
                            {createError}
                        </div>
                    )}

                    <button
                        type="submit"
                        disabled={createMutation.isPending || !partyName.trim()}
                        className="w-full min-h-[44px] rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-50 text-xs font-extrabold text-white dose-press"
                    >
                        {createMutation.isPending
                            ? 'Creating...'
                            : isScheduled
                              ? 'Schedule Party'
                              : 'Start Live Party'}
                    </button>
                </form>
            </ModalShell>

            {isScannerOpen && (
                <Suspense fallback={null}>
                    <QrCodeScannerModal
                        isOpen={isScannerOpen}
                        title="SCAN PARTY QR"
                        subtitle="Scan the host's party QR code to join."
                        onScan={handleQrScan}
                        onClose={() => setIsScannerOpen(false)}
                    />
                </Suspense>
            )}
        </div>
    );
};
