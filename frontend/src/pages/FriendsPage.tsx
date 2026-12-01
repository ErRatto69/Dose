import React, { Suspense, lazy, useState } from 'react';
import { Link } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { QRCodeSVG } from 'qrcode.react';
import {
    Check,
    Copy,
    QrCode,
    RefreshCw,
    ScanLine,
    ShieldAlert,
    UserMinus,
    UserPlus,
    Users,
    X,
} from 'lucide-react';
import { friendsApi } from '@/api/friends.api';
import { queryKeys } from '@/api/queryKeys';
import { ConfirmDialogModal } from '@/components/common/ConfirmDialogModal';
import type { FriendSummary } from '@/types';

const QrCodeScannerModal = lazy(() =>
    import('@/components/friends/QrCodeScannerModal').then((m) => ({
        default: m.QrCodeScannerModal,
    }))
);

function extractFriendCode(raw: string): string {
    const trimmed = raw.trim();
    const match = trimmed.match(/dose:\/\/friend\/([A-Za-z0-9-]+)/i);
    if (match?.[1]) return match[1];
    try {
        const url = new URL(trimmed);
        const param = url.searchParams.get('friendCode');
        if (param) return param;
    } catch {
        // Not a URL, treat as raw code
    }
    return trimmed;
}

export const FriendsPage: React.FC = () => {
    const queryClient = useQueryClient();
    const [codeInput, setCodeInput] = useState('');
    const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(null);
    const [copied, setCopied] = useState(false);
    const [isScannerOpen, setIsScannerOpen] = useState(false);
    const [isRegenerateOpen, setIsRegenerateOpen] = useState(false);
    const [friendToRemove, setFriendToRemove] = useState<FriendSummary | null>(null);
    const [friendToBlock, setFriendToBlock] = useState<FriendSummary | null>(null);

    const { data: overview, isLoading } = useQuery({
        queryKey: queryKeys.friends.list(),
        queryFn: friendsApi.getOverview,
    });

    const { data: myCode } = useQuery({
        queryKey: queryKeys.friends.myCode(),
        queryFn: friendsApi.getMyCode,
    });

    const sendRequestMutation = useMutation({
        mutationFn: (code: string) => friendsApi.sendRequestByCode(code),
        onSuccess: (created) => {
            setCodeInput('');
            setFeedback({
                type: 'success',
                text: `Friend request sent to ${created.username}.`,
            });
            queryClient.invalidateQueries({ queryKey: queryKeys.friends.all() });
        },
        onError: (err: unknown) => {
            const msg =
                (err as { response?: { data?: { detail?: string } } })?.response?.data?.detail ??
                'Could not send friend request. Check the code and try again.';
            setFeedback({ type: 'error', text: msg });
        },
    });

    const regenerateMutation = useMutation({
        mutationFn: friendsApi.regenerateMyCode,
        onSuccess: () => {
            setIsRegenerateOpen(false);
            setFeedback({ type: 'success', text: 'Your friend code has been regenerated.' });
            queryClient.invalidateQueries({ queryKey: queryKeys.friends.myCode() });
        },
    });

    const acceptMutation = useMutation({
        mutationFn: (friendshipId: string) => friendsApi.acceptRequest(friendshipId),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: queryKeys.friends.all() });
        },
    });

    const declineMutation = useMutation({
        mutationFn: (friendshipId: string) => friendsApi.declineRequest(friendshipId),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: queryKeys.friends.all() });
        },
    });

    const removeMutation = useMutation({
        mutationFn: (friendshipId: string) => friendsApi.removeFriendship(friendshipId),
        onSuccess: () => {
            setFriendToRemove(null);
            queryClient.invalidateQueries({ queryKey: queryKeys.friends.all() });
        },
    });

    const blockMutation = useMutation({
        mutationFn: (userId: string) => friendsApi.blockUser(userId),
        onSuccess: () => {
            setFriendToBlock(null);
            queryClient.invalidateQueries({ queryKey: queryKeys.friends.all() });
        },
    });

    const handleCopyCode = async () => {
        if (!myCode?.friendCode) return;
        await navigator.clipboard.writeText(myCode.friendCode);
        setCopied(true);
        window.setTimeout(() => setCopied(false), 1800);
    };

    const handleSendSubmit = (e: React.FormEvent) => {
        e.preventDefault();
        if (!codeInput.trim()) return;
        setFeedback(null);
        sendRequestMutation.mutate(codeInput.trim());
    };

    const handleQrScan = (rawText: string) => {
        const extracted = extractFriendCode(rawText);
        setCodeInput(extracted);
        setFeedback(null);
        sendRequestMutation.mutate(extracted);
    };

    const friends = overview?.friends ?? [];
    const incoming = overview?.incomingRequests ?? [];
    const outgoing = overview?.outgoingRequests ?? [];

    return (
        <div className="space-y-8">
            {/* Page Header */}
            <header className="flex flex-col sm:flex-row sm:items-end sm:justify-between gap-3 border-b border-white/[0.08] pb-5">
                <div>
                    <h1 className="font-display text-3xl sm:text-4xl font-extrabold tracking-wide text-white leading-none">
                        FRIENDS
                    </h1>
                    <p className="text-sm text-zinc-400 mt-1.5">
                        Connect with trusted friends via private QR or friend code.
                    </p>
                </div>
                <div className="inline-flex items-center gap-2 px-3 py-1.5 rounded-full bg-[#111114] border border-white/[0.08] text-xs font-bold text-zinc-300 tabular-nums self-start sm:self-auto">
                    <Users className="w-3.5 h-3.5 text-red-400" aria-hidden="true" />
                    <span>{friends.length} Friends</span>
                </div>
            </header>

            {/* Top Grid: Add Friend + My QR Code */}
            <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
                {/* Add Friend Form */}
                <section className="lg:col-span-7 rounded-2xl bg-[#111114] border border-white/[0.08] p-5 space-y-4">
                    <div className="flex items-center gap-2.5">
                        <div className="w-9 h-9 rounded-xl bg-red-600/15 border border-red-500/35 flex items-center justify-center text-red-400">
                            <UserPlus className="w-4 h-4" aria-hidden="true" />
                        </div>
                        <div>
                            <h2 className="text-base font-bold text-white">Add a Friend</h2>
                            <p className="text-xs text-zinc-400">
                                Enter their friend code or scan their QR code.
                            </p>
                        </div>
                    </div>

                    <form onSubmit={handleSendSubmit} className="flex flex-col sm:flex-row gap-2.5">
                        <input
                            type="text"
                            value={codeInput}
                            onChange={(e) => setCodeInput(e.target.value.toUpperCase())}
                            placeholder="e.g. 7K9M-2P4X-8R"
                            aria-label="Friend code"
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
                                disabled={sendRequestMutation.isPending || !codeInput.trim()}
                                className="min-h-[44px] px-5 rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-50 text-xs font-extrabold text-white flex items-center justify-center gap-1.5 dose-press"
                            >
                                <UserPlus className="w-4 h-4" aria-hidden="true" />
                                <span>{sendRequestMutation.isPending ? 'Sending...' : 'Send Request'}</span>
                            </button>
                        </div>
                    </form>

                    {feedback && (
                        <div
                            className={`rounded-xl px-3.5 py-2.5 text-xs font-semibold border ${
                                feedback.type === 'success'
                                    ? 'bg-emerald-500/10 border-emerald-500/30 text-emerald-300'
                                    : 'bg-red-500/10 border-red-500/30 text-red-300'
                            }`}
                        >
                            {feedback.text}
                        </div>
                    )}
                </section>

                {/* My Friend Code & QR */}
                <section className="lg:col-span-5 rounded-2xl bg-[#111114] border border-white/[0.08] p-5 flex flex-col xs:flex-row sm:flex-row items-center gap-4">
                    <div className="bg-white p-2.5 rounded-xl shrink-0">
                        {myCode?.friendCode ? (
                            <QRCodeSVG
                                value={`dose://friend/${myCode.friendCode}`}
                                size={96}
                                bgColor="#ffffff"
                                fgColor="#09090b"
                                level="M"
                            />
                        ) : (
                            <div className="w-24 h-24 bg-zinc-200 animate-pulse rounded" />
                        )}
                    </div>
                    <div className="min-w-0 flex-1 space-y-2.5">
                        <div className="flex items-center gap-1.5 text-xs font-bold text-zinc-400">
                            <QrCode className="w-3.5 h-3.5 text-red-400" aria-hidden="true" />
                            <span>Your Friend Code</span>
                        </div>
                        <div className="font-mono text-base sm:text-lg font-extrabold tracking-wider text-white tabular-nums truncate">
                            {myCode?.friendCode ?? '••••-••••-••'}
                        </div>
                        <div className="flex flex-wrap items-center gap-2">
                            <button
                                type="button"
                                onClick={handleCopyCode}
                                disabled={!myCode?.friendCode}
                                className="min-h-[36px] px-3 rounded-lg bg-[#0c0c0f] hover:bg-[#18181d] border border-white/10 text-xs font-bold text-zinc-200 flex items-center gap-1.5 dose-press"
                            >
                                {copied ? (
                                    <Check className="w-3.5 h-3.5 text-emerald-400" aria-hidden="true" />
                                ) : (
                                    <Copy className="w-3.5 h-3.5 text-zinc-400" aria-hidden="true" />
                                )}
                                <span>{copied ? 'Copied' : 'Copy'}</span>
                            </button>
                            <button
                                type="button"
                                onClick={() => setIsRegenerateOpen(true)}
                                className="min-h-[36px] px-3 rounded-lg bg-[#0c0c0f] hover:bg-[#18181d] border border-white/10 text-xs font-bold text-zinc-300 flex items-center gap-1.5 dose-press"
                            >
                                <RefreshCw className="w-3.5 h-3.5 text-zinc-400" aria-hidden="true" />
                                <span>Regenerate</span>
                            </button>
                        </div>
                    </div>
                </section>
            </div>

            {/* Incoming & Outgoing Requests */}
            {(incoming.length > 0 || outgoing.length > 0) && (
                <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                    {incoming.length > 0 && (
                        <section className="rounded-2xl bg-[#111114] border border-white/[0.08] overflow-hidden">
                            <div className="px-5 py-3.5 border-b border-white/[0.08] flex items-center justify-between">
                                <h2 className="text-sm font-bold text-white">Incoming Requests</h2>
                                <span className="text-xs font-bold px-2 py-0.5 rounded-full bg-red-600/15 border border-red-500/35 text-red-300 tabular-nums">
                                    {incoming.length}
                                </span>
                            </div>
                            <div className="divide-y divide-white/[0.06]">
                                {incoming.map((req) => (
                                    <div
                                        key={req.friendshipId}
                                        className="px-5 py-3.5 flex items-center justify-between gap-3"
                                    >
                                        <div className="min-w-0">
                                            <div className="text-sm font-bold text-white truncate">
                                                {req.username}
                                            </div>
                                            <div className="text-xs text-zinc-500">
                                                Sent {new Date(req.requestedAtUtc).toLocaleDateString()}
                                            </div>
                                        </div>
                                        <div className="flex items-center gap-2 shrink-0">
                                            <button
                                                type="button"
                                                onClick={() => declineMutation.mutate(req.friendshipId)}
                                                disabled={declineMutation.isPending}
                                                aria-label={`Decline ${req.username}`}
                                                className="min-h-[40px] px-3 rounded-xl bg-[#0c0c0f] hover:bg-white/[0.06] border border-white/10 text-xs font-bold text-zinc-300 flex items-center gap-1 dose-press"
                                            >
                                                <X className="w-3.5 h-3.5" aria-hidden="true" />
                                                <span>Decline</span>
                                            </button>
                                            <button
                                                type="button"
                                                onClick={() => acceptMutation.mutate(req.friendshipId)}
                                                disabled={acceptMutation.isPending}
                                                aria-label={`Accept ${req.username}`}
                                                className="min-h-[40px] px-3.5 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white flex items-center gap-1 dose-press"
                                            >
                                                <Check className="w-3.5 h-3.5" aria-hidden="true" />
                                                <span>Accept</span>
                                            </button>
                                        </div>
                                    </div>
                                ))}
                            </div>
                        </section>
                    )}

                    {outgoing.length > 0 && (
                        <section className="rounded-2xl bg-[#111114] border border-white/[0.08] overflow-hidden">
                            <div className="px-5 py-3.5 border-b border-white/[0.08] flex items-center justify-between">
                                <h2 className="text-sm font-bold text-white">Sent Requests</h2>
                                <span className="text-xs font-bold px-2 py-0.5 rounded-full bg-white/[0.06] border border-white/10 text-zinc-300 tabular-nums">
                                    {outgoing.length}
                                </span>
                            </div>
                            <div className="divide-y divide-white/[0.06]">
                                {outgoing.map((req) => (
                                    <div
                                        key={req.friendshipId}
                                        className="px-5 py-3.5 flex items-center justify-between gap-3"
                                    >
                                        <div className="min-w-0">
                                            <div className="text-sm font-bold text-white truncate">
                                                {req.username}
                                            </div>
                                            <div className="text-xs text-zinc-500">Pending acceptance</div>
                                        </div>
                                        <button
                                            type="button"
                                            onClick={() => removeMutation.mutate(req.friendshipId)}
                                            disabled={removeMutation.isPending}
                                            className="min-h-[38px] px-3 rounded-xl bg-[#0c0c0f] hover:bg-white/[0.06] border border-white/10 text-xs font-bold text-zinc-300 dose-press"
                                        >
                                            Cancel
                                        </button>
                                    </div>
                                ))}
                            </div>
                        </section>
                    )}
                </div>
            )}

            {/* Accepted Friends List */}
            <section className="rounded-2xl bg-[#111114] border border-white/[0.08] overflow-hidden">
                <div className="px-5 py-3.5 border-b border-white/[0.08] flex items-center justify-between">
                    <h2 className="text-sm font-bold text-white">Your Friends</h2>
                </div>

                {isLoading ? (
                    <div className="p-8 text-center text-xs text-zinc-400">Loading friends...</div>
                ) : friends.length === 0 ? (
                    <div className="p-10 text-center space-y-2">
                        <Users className="w-8 h-8 text-zinc-600 mx-auto" aria-hidden="true" />
                        <p className="text-sm font-bold text-zinc-300">No friends yet</p>
                        <p className="text-xs text-zinc-500">
                            Share your QR code or enter a friend&apos;s code above to connect.
                        </p>
                    </div>
                ) : (
                    <div className="divide-y divide-white/[0.06]">
                        {friends.map((friend) => (
                            <div
                                key={friend.friendshipId}
                                className="px-4 sm:px-5 py-3.5 flex flex-wrap sm:flex-nowrap items-center justify-between gap-3"
                            >
                                <Link
                                    to={`/friends/${friend.userId}`}
                                    className="flex items-center gap-3 min-w-0 flex-1 group"
                                >
                                    <div className="w-10 h-10 rounded-xl bg-[#0c0c0f] border border-red-600/35 flex items-center justify-center text-sm font-extrabold text-red-400 shrink-0">
                                        {friend.username.charAt(0).toUpperCase()}
                                    </div>
                                    <div className="min-w-0">
                                        <div className="text-sm font-bold text-white group-hover:text-red-300 truncate transition-colors">
                                            {friend.username}
                                        </div>
                                        <div className="text-xs text-zinc-500">
                                            Friends since {new Date(friend.friendsSinceUtc).toLocaleDateString()}
                                        </div>
                                    </div>
                                </Link>

                                <div className="flex items-center gap-2 shrink-0">
                                    <Link
                                        to={`/friends/${friend.userId}`}
                                        className="min-h-[38px] px-3.5 rounded-xl bg-[#18181d] hover:bg-white/[0.08] border border-white/10 text-xs font-bold text-zinc-200 flex items-center dose-press"
                                    >
                                        View Passport
                                    </Link>
                                    <button
                                        type="button"
                                        onClick={() => setFriendToRemove(friend)}
                                        aria-label={`Remove ${friend.username}`}
                                        className="w-9 h-9 rounded-xl bg-[#0c0c0f] hover:bg-white/[0.06] border border-white/10 text-zinc-400 hover:text-zinc-200 flex items-center justify-center dose-press"
                                    >
                                        <UserMinus className="w-4 h-4" aria-hidden="true" />
                                    </button>
                                    <button
                                        type="button"
                                        onClick={() => setFriendToBlock(friend)}
                                        aria-label={`Block ${friend.username}`}
                                        className="w-9 h-9 rounded-xl bg-[#0c0c0f] hover:bg-red-600/15 border border-white/10 hover:border-red-500/35 text-zinc-400 hover:text-red-400 flex items-center justify-center dose-press"
                                    >
                                        <ShieldAlert className="w-4 h-4" aria-hidden="true" />
                                    </button>
                                </div>
                            </div>
                        ))}
                    </div>
                )}
            </section>

            {/* Lazy-loaded QR Scanner Modal */}
            {isScannerOpen && (
                <Suspense fallback={null}>
                    <QrCodeScannerModal
                        isOpen={isScannerOpen}
                        title="SCAN FRIEND QR"
                        subtitle="Scan a friend's Dose QR code to send a request."
                        onScan={handleQrScan}
                        onClose={() => setIsScannerOpen(false)}
                    />
                </Suspense>
            )}

            {/* Confirm Regenerate Code */}
            <ConfirmDialogModal
                isOpen={isRegenerateOpen}
                title="Regenerate Friend Code?"
                message="Your previous QR code and friend code will stop working immediately."
                confirmLabel="Regenerate"
                isDestructive
                isLoading={regenerateMutation.isPending}
                onConfirm={() => regenerateMutation.mutate()}
                onCancel={() => setIsRegenerateOpen(false)}
            />

            {/* Confirm Unfriend */}
            <ConfirmDialogModal
                isOpen={!!friendToRemove}
                title={`Remove ${friendToRemove?.username ?? 'Friend'}?`}
                message="They will no longer appear in your friends list or have access to your Passport."
                confirmLabel="Remove Friend"
                isDestructive
                isLoading={removeMutation.isPending}
                onConfirm={() => friendToRemove && removeMutation.mutate(friendToRemove.friendshipId)}
                onCancel={() => setFriendToRemove(null)}
            />

            {/* Confirm Block */}
            <ConfirmDialogModal
                isOpen={!!friendToBlock}
                title={`Block ${friendToBlock?.username ?? 'User'}?`}
                message="They will be removed from your friends and will not be able to send you friend requests."
                confirmLabel="Block User"
                isDestructive
                isLoading={blockMutation.isPending}
                onConfirm={() => friendToBlock && blockMutation.mutate(friendToBlock.userId)}
                onCancel={() => setFriendToBlock(null)}
            />
        </div>
    );
};
