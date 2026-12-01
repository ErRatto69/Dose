import React, { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { QRCodeSVG } from 'qrcode.react';
import {
    ArrowLeft,
    Check,
    Copy,
    Crown,
    LogOut,
    Play,
    Plus,
    Power,
    RefreshCw,
    ShieldCheck,
    Sparkles,
    Trash2,
    Tv,
    UserPlus,
    Users,
    Wine,
} from 'lucide-react';
import { partiesApi } from '@/api/parties.api';
import { friendsApi } from '@/api/friends.api';
import { drinksApi } from '@/api/drinks.api';
import { queryKeys } from '@/api/queryKeys';
import { ConfirmDialogModal } from '@/components/common/ConfirmDialogModal';
import { ModalShell } from '@/components/common/ModalShell';
import { DrinkThumbnail } from '@/components/drink/DrinkThumbnail';
import { usePartyRealtimeRoom } from '@/components/realtime/liveHubContext';
import { useAuthStore } from '@/store/useAuthStore';
import { usePreferencesStore } from '@/store/usePreferencesStore';
import { formatVolume } from '@/utils/units';
import type { CreateDrinkIngredientInput, FeaturedMenuItemInput, Ingredient } from '@/types';

export const PartyRoomPage: React.FC = () => {
    const { partyId } = useParams<{ partyId: string }>();
    const navigate = useNavigate();
    const queryClient = useQueryClient();
    const currentUserId = useAuthStore((s) => s.user?.id);
    const preferredUnit = usePreferencesStore((s) => s.preferredUnit);

    usePartyRealtimeRoom(partyId);

    const [copiedCode, setCopiedCode] = useState(false);
    const [orderFeedback, setOrderFeedback] = useState<string | null>(null);
    const [isOrderCatalogOpen, setIsOrderCatalogOpen] = useState(false);
    const [orderSearch, setOrderSearch] = useState('');
    const [isCloseConfirmOpen, setIsCloseConfirmOpen] = useState(false);
    const [isLeaveConfirmOpen, setIsLeaveConfirmOpen] = useState(false);
    const [isInviteOpen, setIsInviteOpen] = useState(false);
    const [selectedFriendIds, setSelectedFriendIds] = useState<Set<string>>(new Set());

    // Curate Tonight's Menu Modal
    const [isMenuModalOpen, setIsMenuModalOpen] = useState(false);
    const [menuItems, setMenuItems] = useState<FeaturedMenuItemInput[]>([]);
    const [menuSearch, setMenuSearch] = useState('');

    // Create Ephemeral Party Drink Modal
    const [isAddDrinkOpen, setIsAddDrinkOpen] = useState(false);
    const [drinkName, setDrinkName] = useState('');
    const [drinkDesc, setDrinkDesc] = useState('');
    const [drinkGlass, setDrinkGlass] = useState('Highball');
    const [drinkSteps, setDrinkSteps] = useState('Pour over ice and stir gently.');
    const [selectedIngId, setSelectedIngId] = useState('');
    const [selectedIngCl, setSelectedIngCl] = useState('5');
    const [drinkIngredients, setDrinkIngredients] = useState<
        Array<CreateDrinkIngredientInput & { name: string }>
    >([]);
    const [drinkError, setDrinkError] = useState<string | null>(null);

    const { data: party, isLoading, isError } = useQuery({
        queryKey: queryKeys.parties.detail(partyId ?? ''),
        queryFn: () => partiesApi.getPartyDetail(partyId ?? ''),
        enabled: !!partyId,
    });

    const { data: partyOrders = [] } = useQuery({
        queryKey: queryKeys.parties.orders(partyId ?? ''),
        queryFn: () => partiesApi.getOrders(partyId ?? ''),
        enabled: !!partyId && party?.status === 'Active',
    });

    const { data: orderCatalogPage } = useQuery({
        queryKey: ['drinks', 'party-order-picker', orderSearch],
        queryFn: () =>
            drinksApi.getCatalog({
                pageNumber: 1,
                pageSize: 20,
                search: orderSearch || undefined,
            }),
        enabled: isOrderCatalogOpen,
    });

    const { data: friendsOverview } = useQuery({
        queryKey: queryKeys.friends.list(),
        queryFn: friendsApi.getOverview,
        enabled: isInviteOpen,
    });

    const { data: catalogPage } = useQuery({
        queryKey: ['drinks', 'party-menu-picker', menuSearch],
        queryFn: () =>
            drinksApi.getCatalog({
                pageNumber: 1,
                pageSize: 20,
                search: menuSearch || undefined,
            }),
        enabled: isMenuModalOpen,
    });

    const { data: allIngredients = [] } = useQuery<Ingredient[]>({
        queryKey: ['ingredients', 'all-for-party'],
        queryFn: () => drinksApi.getAllIngredients(),
        enabled: isAddDrinkOpen,
    });

    const invalidateParty = () => {
        queryClient.invalidateQueries({ queryKey: queryKeys.parties.all() });
        if (partyId) {
            queryClient.invalidateQueries({ queryKey: queryKeys.parties.detail(partyId) });
        }
    };

    const activateMutation = useMutation({
        mutationFn: () => partiesApi.activateParty(partyId!),
        onSuccess: invalidateParty,
    });

    const closeMutation = useMutation({
        mutationFn: () => partiesApi.closeParty(partyId!),
        onSuccess: () => {
            setIsCloseConfirmOpen(false);
            invalidateParty();
        },
    });

    const leaveMutation = useMutation({
        mutationFn: () => partiesApi.leaveParty(partyId!),
        onSuccess: () => {
            setIsLeaveConfirmOpen(false);
            queryClient.invalidateQueries({ queryKey: queryKeys.parties.all() });
            navigate('/parties');
        },
    });

    const privacyMutation = useMutation({
        mutationFn: (share: boolean) => partiesApi.updatePrivacy(partyId!, share),
        onSuccess: invalidateParty,
    });

    const regenerateCodeMutation = useMutation({
        mutationFn: () => partiesApi.regenerateInviteCode(partyId!),
        onSuccess: invalidateParty,
    });

    const roleMutation = useMutation({
        mutationFn: ({ targetUserId, role }: { targetUserId: string; role: 'Bartender' | 'Guest' }) =>
            partiesApi.assignRole(partyId!, targetUserId, role),
        onSuccess: invalidateParty,
    });

    const removeParticipantMutation = useMutation({
        mutationFn: (targetUserId: string) => partiesApi.removeParticipant(partyId!, targetUserId),
        onSuccess: invalidateParty,
    });

    const inviteMutation = useMutation({
        mutationFn: (ids: string[]) => partiesApi.inviteFriends(partyId!, ids),
        onSuccess: () => {
            setIsInviteOpen(false);
            setSelectedFriendIds(new Set());
            invalidateParty();
        },
    });

    const saveMenuMutation = useMutation({
        mutationFn: (items: FeaturedMenuItemInput[]) => partiesApi.updateFeaturedMenu(partyId!, items),
        onSuccess: () => {
            setIsMenuModalOpen(false);
            invalidateParty();
        },
    });

    const autoSuggestMutation = useMutation({
        mutationFn: () => partiesApi.autoSuggestFeaturedMenu(partyId!),
        onSuccess: (suggested) => {
            setMenuItems(suggested);
        },
    });

    const createDrinkMutation = useMutation({
        mutationFn: () =>
            partiesApi.createPartyDrink(partyId!, {
                name: drinkName.trim(),
                description: drinkDesc.trim(),
                glassType: drinkGlass.trim() || undefined,
                preparationSteps: drinkSteps
                    .split('\n')
                    .map((s) => s.trim())
                    .filter(Boolean),
                ingredients: drinkIngredients.map((ing, idx) => ({
                    ingredientId: ing.ingredientId,
                    amountCl: ing.amountCl,
                    isOptional: false,
                    sortOrder: idx + 1,
                })),
            }),
        onSuccess: () => {
            setIsAddDrinkOpen(false);
            setDrinkName('');
            setDrinkDesc('');
            setDrinkIngredients([]);
            setDrinkError(null);
            invalidateParty();
        },
        onError: (err: unknown) => {
            const msg =
                (err as { response?: { data?: { detail?: string } } })?.response?.data?.detail ??
                'Failed to create party drink.';
            setDrinkError(msg);
        },
    });

    const deleteDrinkMutation = useMutation({
        mutationFn: (drinkId: string) => partiesApi.deletePartyDrink(partyId!, drinkId),
        onSuccess: invalidateParty,
    });

    const placeOrderMutation = useMutation({
        mutationFn: ({ drinkId }: { drinkId: string }) => partiesApi.placeOrder(partyId!, drinkId),
        onSuccess: (created) => {
            setOrderFeedback(`Ordered ${created.drinkName} at the bar.`);
            setIsOrderCatalogOpen(false);
            if (partyId) {
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.orders(partyId) });
            }
        },
        onError: (err: unknown) => {
            const msg =
                (err as { response?: { data?: { detail?: string } } })?.response?.data?.detail ??
                'Could not place order.';
            setOrderFeedback(msg);
        },
    });

    const cancelOrderMutation = useMutation({
        mutationFn: (orderId: string) => partiesApi.updateOrderStatus(partyId!, orderId, 'Cancelled'),
        onSuccess: () => {
            if (partyId) {
                queryClient.invalidateQueries({ queryKey: queryKeys.parties.orders(partyId) });
            }
        },
    });

    if (isLoading) {
        return <div className="p-10 text-center text-xs text-zinc-400">Loading party room...</div>;
    }

    if (isError || !party) {
        return (
            <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-8 text-center space-y-3">
                <p className="text-sm font-bold text-white">Party not found or access denied</p>
                <Link
                    to="/parties"
                    className="inline-flex items-center gap-2 min-h-[40px] px-4 rounded-full bg-red-600 text-xs font-extrabold text-white"
                >
                    <ArrowLeft className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>Back to Parties</span>
                </Link>
            </div>
        );
    }

    const isHost = party.myRole === 'Host';
    const isManager = party.myRole === 'Host' || party.myRole === 'Bartender';
    const isClosed = party.status === 'Closed';
    const isActive = party.status === 'Active';
    const myActiveOrders = partyOrders.filter(
        (o) =>
            o.guestUserId === currentUserId &&
            (o.status === 'Pending' || o.status === 'Preparing' || o.status === 'Ready')
    );

    const handleCopyInviteCode = async () => {
        if (!party.inviteCode) return;
        await navigator.clipboard.writeText(party.inviteCode);
        setCopiedCode(true);
        window.setTimeout(() => setCopiedCode(false), 1800);
    };

    const toggleMenuDrink = (drinkId: string) => {
        setMenuItems((prev) => {
            if (prev.some((i) => i.drinkId === drinkId)) {
                return prev.filter((i) => i.drinkId !== drinkId);
            }
            if (prev.length >= 6) return prev;
            return [...prev, { drinkId, curatedNote: '' }];
        });
    };

    const handleAddIngredient = () => {
        if (!selectedIngId) return;
        const ing = allIngredients.find((i) => i.id === selectedIngId);
        const amount = Number(selectedIngCl);
        if (!ing || !amount || amount <= 0) return;

        setDrinkIngredients((prev) => [
            ...prev,
            {
                ingredientId: ing.id,
                name: ing.name,
                amountCl: amount,
                isOptional: false,
                sortOrder: prev.length + 1,
            },
        ]);
        setSelectedIngId('');
    };

    return (
        <div className="space-y-8">
            <div className="flex items-center justify-between gap-3 flex-wrap">
                <Link
                    to="/parties"
                    className="min-h-[40px] px-3.5 rounded-full bg-[#111114] hover:bg-[#18181d] border border-white/10 text-xs font-bold text-zinc-300 inline-flex items-center gap-1.5 dose-press"
                >
                    <ArrowLeft className="w-3.5 h-3.5" aria-hidden="true" />
                    <span>All Parties</span>
                </Link>

                <div className="flex items-center gap-2 flex-wrap">
                    {isManager && isActive && (
                        <Link
                            to={`/parties/${partyId}/kds`}
                            className="min-h-[40px] px-4 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white inline-flex items-center gap-1.5 dose-press"
                        >
                            <Tv className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Open Bar KDS</span>
                        </Link>
                    )}
                    {isHost && party.status === 'Scheduled' && (
                        <button
                            type="button"
                            onClick={() => activateMutation.mutate()}
                            disabled={activateMutation.isPending}
                            className="min-h-[40px] px-4 rounded-full bg-emerald-600 hover:bg-emerald-500 text-xs font-extrabold text-white inline-flex items-center gap-1.5 dose-press"
                        >
                            <Play className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Start Now</span>
                        </button>
                    )}
                    {isHost && !isClosed && (
                        <button
                            type="button"
                            onClick={() => setIsCloseConfirmOpen(true)}
                            className="min-h-[40px] px-4 rounded-full bg-[#18181d] hover:bg-red-600/20 border border-red-500/35 text-xs font-bold text-red-300 inline-flex items-center gap-1.5 dose-press"
                        >
                            <Power className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Close Party</span>
                        </button>
                    )}
                    {!isHost && !isClosed && (
                        <button
                            type="button"
                            onClick={() => setIsLeaveConfirmOpen(true)}
                            className="min-h-[40px] px-4 rounded-full bg-[#18181d] border border-white/10 text-xs font-bold text-zinc-300 inline-flex items-center gap-1.5 dose-press"
                        >
                            <LogOut className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Leave</span>
                        </button>
                    )}
                </div>
            </div>

            {/* Party Hero & Invite Code */}
            <section className="rounded-2xl bg-[#111114] border border-white/[0.08] p-5 sm:p-6 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <div className="lg:col-span-7 space-y-3">
                    <div className="flex items-center gap-2.5 flex-wrap">
                        <h1 className="font-display text-3xl sm:text-4xl font-extrabold tracking-wide text-white leading-none">
                            {party.name.toUpperCase()}
                        </h1>
                        <span
                            className={`text-xs font-bold px-2.5 py-0.5 rounded-full border ${
                                party.status === 'Active'
                                    ? 'bg-emerald-500/15 border-emerald-500/35 text-emerald-300'
                                    : party.status === 'Scheduled'
                                      ? 'bg-amber-500/15 border-amber-500/35 text-amber-300'
                                      : 'bg-zinc-800 border-white/10 text-zinc-400'
                            }`}
                        >
                            {party.status}
                        </span>
                    </div>
                    {party.description && (
                        <p className="text-sm text-zinc-300 leading-relaxed">{party.description}</p>
                    )}
                    <div className="text-xs text-zinc-400">
                        Hosted by <span className="text-zinc-200 font-semibold">{party.hostUsername}</span> · Your role:{' '}
                        <span className="text-red-300 font-bold">{party.myRole}</span>
                    </div>

                    {!isClosed && (
                        <label className="inline-flex items-center gap-2 pt-2 cursor-pointer select-none">
                            <input
                                type="checkbox"
                                checked={party.shareSafetyStatusWithBartender}
                                onChange={(e) => privacyMutation.mutate(e.target.checked)}
                                className="accent-red-600 w-4 h-4 rounded"
                            />
                            <span className="text-xs text-zinc-300">
                                <ShieldCheck className="w-3.5 h-3.5 text-emerald-400 inline mr-1 -mt-0.5" aria-hidden="true" />
                                Share my traffic-light safety status with Party Bartenders
                            </span>
                        </label>
                    )}
                </div>

                {party.inviteCode && !isClosed && (
                    <div className="lg:col-span-5 rounded-xl bg-[#0c0c0f] border border-white/[0.08] p-4 flex items-center gap-4">
                        <div className="bg-white p-2 rounded-lg shrink-0">
                            <QRCodeSVG
                                value={`dose://party/${party.inviteCode}`}
                                size={84}
                                bgColor="#ffffff"
                                fgColor="#09090b"
                                level="M"
                            />
                        </div>
                        <div className="min-w-0 flex-1 space-y-2">
                            <div className="text-[11px] font-bold text-zinc-400">Party Invite Code</div>
                            <div className="font-mono text-base font-extrabold tracking-wider text-white tabular-nums truncate">
                                {party.inviteCode}
                            </div>
                            <div className="flex flex-wrap gap-1.5">
                                <button
                                    type="button"
                                    onClick={handleCopyInviteCode}
                                    className="min-h-[34px] px-2.5 rounded-lg bg-[#18181d] border border-white/10 text-xs font-bold text-zinc-200 inline-flex items-center gap-1 dose-press"
                                >
                                    {copiedCode ? (
                                        <Check className="w-3 h-3 text-emerald-400" aria-hidden="true" />
                                    ) : (
                                        <Copy className="w-3 h-3 text-zinc-400" aria-hidden="true" />
                                    )}
                                    <span>{copiedCode ? 'Copied' : 'Copy'}</span>
                                </button>
                                {isHost && (
                                    <button
                                        type="button"
                                        onClick={() => regenerateCodeMutation.mutate()}
                                        className="min-h-[34px] px-2.5 rounded-lg bg-[#18181d] border border-white/10 text-xs font-bold text-zinc-300 inline-flex items-center gap-1 dose-press"
                                    >
                                        <RefreshCw className="w-3 h-3" aria-hidden="true" />
                                        <span>New Code</span>
                                    </button>
                                )}
                            </div>
                        </div>
                    </div>
                )}
            </section>

            {/* Live Bar: My Active Orders & Quick Order */}
            {isActive && (
                <section className="rounded-2xl bg-[#111114] border border-white/[0.08] p-4 sm:p-5 space-y-3">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                        <div>
                            <h2 className="text-sm font-bold text-white">Live Bar</h2>
                            <p className="text-xs text-zinc-400">
                                Order from Tonight&apos;s Menu, Party Specials, or the full catalog.
                            </p>
                        </div>
                        <button
                            type="button"
                            onClick={() => setIsOrderCatalogOpen(true)}
                            className="min-h-[38px] px-4 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white inline-flex items-center gap-1.5 dose-press"
                        >
                            <Wine className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Browse &amp; Order</span>
                        </button>
                    </div>

                    {orderFeedback && (
                        <div className="rounded-xl px-3 py-2 text-xs font-semibold bg-emerald-500/10 border border-emerald-500/30 text-emerald-300">
                            {orderFeedback}
                        </div>
                    )}

                    {myActiveOrders.length > 0 && (
                        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-2.5 pt-1">
                            {myActiveOrders.map((o) => (
                                <div
                                    key={o.id}
                                    className="rounded-xl bg-[#0c0c0f] border border-white/[0.08] px-3.5 py-2.5 flex items-center justify-between gap-2"
                                >
                                    <div className="min-w-0">
                                        <div className="text-xs font-bold text-white truncate">
                                            {o.drinkName}
                                        </div>
                                        <div
                                            className={`text-[11px] font-bold mt-0.5 ${
                                                o.status === 'Ready'
                                                    ? 'text-emerald-300'
                                                    : o.status === 'Preparing'
                                                      ? 'text-amber-300'
                                                      : 'text-zinc-400'
                                            }`}
                                        >
                                            {o.status === 'Ready' ? 'Ready for pickup!' : o.status}
                                        </div>
                                    </div>
                                    {o.status === 'Pending' && (
                                        <button
                                            type="button"
                                            onClick={() => cancelOrderMutation.mutate(o.id)}
                                            className="min-h-[32px] px-2.5 rounded-lg bg-[#18181d] border border-white/10 text-[11px] font-bold text-zinc-300"
                                        >
                                            Cancel
                                        </button>
                                    )}
                                </div>
                            ))}
                        </div>
                    )}
                </section>
            )}

            {/* Tonight's Menu */}
            <section className="space-y-4">
                <div className="flex items-center justify-between gap-3 flex-wrap">
                    <div className="flex items-center gap-2">
                        <Sparkles className="w-4 h-4 text-red-400" aria-hidden="true" />
                        <h2 className="font-display text-2xl font-extrabold tracking-wide text-white">
                            TONIGHT&apos;S MENU
                        </h2>
                    </div>
                    {isManager && !isClosed && (
                        <button
                            type="button"
                            onClick={() => {
                                setMenuItems(
                                    party.featuredMenu.map((f) => ({
                                        drinkId: f.drinkId,
                                        curatedNote: f.curatedNote ?? '',
                                    }))
                                );
                                setIsMenuModalOpen(true);
                            }}
                            className="min-h-[38px] px-3.5 rounded-full bg-[#18181d] hover:bg-white/[0.08] border border-white/10 text-xs font-bold text-zinc-200 dose-press"
                        >
                            Curate Menu
                        </button>
                    )}
                </div>

                {party.featuredMenu.length === 0 ? (
                    <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-8 text-center text-xs text-zinc-500">
                        No cocktails curated on Tonight&apos;s Menu yet.
                    </div>
                ) : (
                    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
                        {party.featuredMenu.map((item) => (
                            <div
                                key={item.drinkId}
                                className="rounded-2xl bg-[#111114] border border-white/[0.08] overflow-hidden flex flex-col"
                            >
                                <div className="p-4 flex items-center gap-3.5">
                                    <DrinkThumbnail
                                        alt={item.name}
                                        imageUrl={item.imageUrl}
                                        sizeClass="w-16 h-16 rounded-xl"
                                    />
                                    <div className="min-w-0 flex-1">
                                        <div className="flex items-center gap-1.5">
                                            <h3 className="font-display text-xl font-extrabold text-white truncate">
                                                {item.name}
                                            </h3>
                                            {item.isPartyExclusive && (
                                                <span className="text-[10px] font-bold px-1.5 py-0.5 rounded bg-red-600/20 text-red-300 border border-red-500/30 shrink-0">
                                                    Party
                                                </span>
                                            )}
                                        </div>
                                        <div className="text-xs text-zinc-400 tabular-nums mt-0.5">
                                            {item.cachedAbv.toFixed(1)}% ABV ·{' '}
                                            {formatVolume(item.cachedTotalVolumeCl, preferredUnit)}
                                        </div>
                                        {item.curatedNote && (
                                            <p className="text-xs text-amber-300/90 mt-1 line-clamp-1">
                                                {item.curatedNote}
                                            </p>
                                        )}
                                    </div>
                                </div>
                                {isActive && (
                                    <div className="px-4 pb-4">
                                        <button
                                            type="button"
                                            disabled={placeOrderMutation.isPending}
                                            onClick={() => placeOrderMutation.mutate({ drinkId: item.drinkId })}
                                            className="w-full min-h-[38px] rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-50 text-xs font-extrabold text-white dose-press"
                                        >
                                            Order at Bar
                                        </button>
                                    </div>
                                )}
                            </div>
                        ))}
                    </div>
                )}
            </section>

            {/* Ephemeral Party-Exclusive Drinks */}
            <section className="space-y-4">
                <div className="flex items-center justify-between gap-3 flex-wrap">
                    <div className="flex items-center gap-2">
                        <Wine className="w-4 h-4 text-red-400" aria-hidden="true" />
                        <h2 className="font-display text-2xl font-extrabold tracking-wide text-white">
                            PARTY SPECIALS
                        </h2>
                    </div>
                    {isManager && !isClosed && (
                        <button
                            type="button"
                            onClick={() => setIsAddDrinkOpen(true)}
                            className="min-h-[38px] px-4 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white inline-flex items-center gap-1.5 dose-press"
                        >
                            <Plus className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Add Party Drink</span>
                        </button>
                    )}
                </div>

                {party.partyDrinks.length === 0 ? (
                    <div className="rounded-2xl bg-[#111114] border border-white/[0.08] p-6 text-center text-xs text-zinc-500">
                        No party-exclusive drinks created yet. Custom drinks created here are automatically cleaned up when the party closes.
                    </div>
                ) : (
                    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
                        {party.partyDrinks.map((d) => (
                            <div
                                key={d.id}
                                className="rounded-2xl bg-[#111114] border border-white/[0.08] p-4 flex items-center justify-between gap-3"
                            >
                                <div className="min-w-0">
                                    <div className="font-display text-xl font-extrabold text-white truncate">
                                        {d.name}
                                    </div>
                                    <div className="text-xs text-zinc-400 tabular-nums mt-0.5">
                                        {d.abvPercent.toFixed(1)}% ABV · {formatVolume(d.totalVolumeCl, preferredUnit)}
                                    </div>
                                    <p className="text-xs text-zinc-500 mt-1 line-clamp-1">{d.description}</p>
                                </div>
                                <div className="flex items-center gap-1.5 shrink-0">
                                    {isActive && (
                                        <button
                                            type="button"
                                            disabled={placeOrderMutation.isPending}
                                            onClick={() => placeOrderMutation.mutate({ drinkId: d.id })}
                                            className="min-h-[36px] px-3 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white dose-press"
                                        >
                                            Order
                                        </button>
                                    )}
                                    {isManager && !isClosed && (
                                        <button
                                            type="button"
                                            onClick={() => deleteDrinkMutation.mutate(d.id)}
                                            aria-label={`Delete ${d.name}`}
                                            className="w-9 h-9 rounded-xl bg-[#0c0c0f] border border-white/10 text-zinc-400 hover:text-red-400 flex items-center justify-center shrink-0 dose-press"
                                        >
                                            <Trash2 className="w-4 h-4" aria-hidden="true" />
                                        </button>
                                    )}
                                </div>
                            </div>
                        ))}
                    </div>
                )}
            </section>

            {/* Participants & Bartender Roles */}
            <section className="rounded-2xl bg-[#111114] border border-white/[0.08] overflow-hidden">
                <div className="px-5 py-3.5 border-b border-white/[0.08] flex items-center justify-between gap-3">
                    <div className="flex items-center gap-2">
                        <Users className="w-4 h-4 text-red-400" aria-hidden="true" />
                        <h2 className="text-sm font-bold text-white">
                            Guests & Crew ({party.participants.filter((p) => p.status === 'Joined').length}/
                            {party.maxParticipants})
                        </h2>
                    </div>
                    {isHost && !isClosed && (
                        <button
                            type="button"
                            onClick={() => setIsInviteOpen(true)}
                            className="min-h-[36px] px-3.5 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white inline-flex items-center gap-1.5 dose-press"
                        >
                            <UserPlus className="w-3.5 h-3.5" aria-hidden="true" />
                            <span>Invite Friends</span>
                        </button>
                    )}
                </div>

                <div className="divide-y divide-white/[0.06]">
                    {party.participants.map((p) => (
                        <div
                            key={p.userId}
                            className="px-4 sm:px-5 py-3.5 flex flex-wrap sm:flex-nowrap items-center justify-between gap-3"
                        >
                            <div className="flex items-center gap-3 min-w-0">
                                <div className="w-9 h-9 rounded-xl bg-[#0c0c0f] border border-white/10 flex items-center justify-center text-xs font-extrabold text-zinc-200 shrink-0">
                                    {p.username.charAt(0).toUpperCase()}
                                </div>
                                <div className="min-w-0">
                                    <div className="flex items-center gap-2">
                                        <span className="text-sm font-bold text-white truncate">
                                            {p.username}
                                        </span>
                                        <span
                                            className={`text-[11px] font-bold px-2 py-0.5 rounded-full border inline-flex items-center gap-1 ${
                                                p.role === 'Host'
                                                    ? 'bg-red-600/15 border-red-500/35 text-red-300'
                                                    : p.role === 'Bartender'
                                                      ? 'bg-amber-500/15 border-amber-500/35 text-amber-300'
                                                      : 'bg-white/[0.04] border-white/10 text-zinc-400'
                                            }`}
                                        >
                                            {p.role === 'Host' && <Crown className="w-3 h-3" aria-hidden="true" />}
                                            {p.role}
                                        </span>
                                        {p.status === 'Invited' && (
                                            <span className="text-[11px] text-zinc-500">Invited</span>
                                        )}
                                    </div>
                                </div>
                            </div>

                            {isHost && !isClosed && p.role !== 'Host' && (
                                <div className="flex items-center gap-2 shrink-0">
                                    {p.status === 'Joined' && (
                                        <button
                                            type="button"
                                            onClick={() =>
                                                roleMutation.mutate({
                                                    targetUserId: p.userId,
                                                    role: p.role === 'Bartender' ? 'Guest' : 'Bartender',
                                                })
                                            }
                                            className="min-h-[34px] px-3 rounded-lg bg-[#18181d] hover:bg-white/[0.08] border border-white/10 text-xs font-bold text-zinc-200 dose-press"
                                        >
                                            {p.role === 'Bartender' ? 'Revoke Bartender' : 'Make Bartender'}
                                        </button>
                                    )}
                                    <button
                                        type="button"
                                        onClick={() => removeParticipantMutation.mutate(p.userId)}
                                        aria-label={`Remove ${p.username}`}
                                        className="w-8 h-8 rounded-lg bg-[#0c0c0f] border border-white/10 text-zinc-400 hover:text-red-400 flex items-center justify-center dose-press"
                                    >
                                        <Trash2 className="w-3.5 h-3.5" aria-hidden="true" />
                                    </button>
                                </div>
                            )}
                        </div>
                    ))}
                </div>
            </section>

            {/* Invite Friends Modal */}
            <ModalShell
                isOpen={isInviteOpen}
                onClose={() => setIsInviteOpen(false)}
                title="INVITE FRIENDS"
                subtitle="Select accepted friends to invite to this party."
                maxWidthClass="sm:max-w-md"
            >
                <div className="p-5 space-y-4">
                    {(friendsOverview?.friends ?? []).length === 0 ? (
                        <p className="text-xs text-zinc-400 text-center py-4">
                            You have no accepted friends yet. Add friends first!
                        </p>
                    ) : (
                        <div className="divide-y divide-white/[0.06] rounded-xl bg-[#0c0c0f] border border-white/[0.08] max-h-64 overflow-y-auto">
                            {(friendsOverview?.friends ?? []).map((f) => {
                                const checked = selectedFriendIds.has(f.userId);
                                return (
                                    <label
                                        key={f.userId}
                                        className="px-4 py-3 flex items-center justify-between gap-3 cursor-pointer"
                                    >
                                        <span className="text-sm font-bold text-white">{f.username}</span>
                                        <input
                                            type="checkbox"
                                            checked={checked}
                                            onChange={() =>
                                                setSelectedFriendIds((prev) => {
                                                    const next = new Set(prev);
                                                    if (next.has(f.userId)) next.delete(f.userId);
                                                    else next.add(f.userId);
                                                    return next;
                                                })
                                            }
                                            className="accent-red-600 w-4 h-4"
                                        />
                                    </label>
                                );
                            })}
                        </div>
                    )}
                    <button
                        type="button"
                        disabled={selectedFriendIds.size === 0 || inviteMutation.isPending}
                        onClick={() => inviteMutation.mutate(Array.from(selectedFriendIds))}
                        className="w-full min-h-[44px] rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-50 text-xs font-extrabold text-white dose-press"
                    >
                        {inviteMutation.isPending ? 'Sending Invites...' : `Send ${selectedFriendIds.size} Invite(s)`}
                    </button>
                </div>
            </ModalShell>

            {/* Curate Tonight's Menu Modal */}
            <ModalShell
                isOpen={isMenuModalOpen}
                onClose={() => setIsMenuModalOpen(false)}
                title="CURATE TONIGHT'S MENU"
                subtitle={`Select up to 6 cocktails (${menuItems.length}/6 selected).`}
                maxWidthClass="sm:max-w-lg"
            >
                <div className="p-5 space-y-4">
                    <div className="flex gap-2">
                        <input
                            type="text"
                            value={menuSearch}
                            onChange={(e) => setMenuSearch(e.target.value)}
                            placeholder="Search catalog drinks..."
                            className="flex-1 min-h-[40px] px-3 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white placeholder:text-zinc-500 focus:outline-none focus:border-red-500/60"
                        />
                        <button
                            type="button"
                            onClick={() => autoSuggestMutation.mutate()}
                            disabled={autoSuggestMutation.isPending}
                            className="min-h-[40px] px-3.5 rounded-xl bg-[#18181d] border border-white/10 text-xs font-bold text-amber-300 dose-press"
                        >
                            Auto-Suggest
                        </button>
                    </div>

                    <div className="divide-y divide-white/[0.06] rounded-xl bg-[#0c0c0f] border border-white/[0.08] max-h-64 overflow-y-auto">
                        {[...party.partyDrinks, ...(catalogPage?.items ?? [])].map((d) => {
                            const selected = menuItems.some((m) => m.drinkId === d.id);
                            return (
                                <button
                                    key={d.id}
                                    type="button"
                                    onClick={() => toggleMenuDrink(d.id)}
                                    className={`w-full px-4 py-2.5 flex items-center justify-between gap-3 text-left ${
                                        selected ? 'bg-red-600/15' : 'hover:bg-white/[0.03]'
                                    }`}
                                >
                                    <div>
                                        <div className="text-sm font-bold text-white">{d.name}</div>
                                        <div className="text-[11px] text-zinc-400 tabular-nums">
                                            {d.abvPercent.toFixed(1)}% ABV
                                        </div>
                                    </div>
                                    {selected && <Check className="w-4 h-4 text-red-400 shrink-0" aria-hidden="true" />}
                                </button>
                            );
                        })}
                    </div>

                    <button
                        type="button"
                        onClick={() => saveMenuMutation.mutate(menuItems)}
                        disabled={saveMenuMutation.isPending}
                        className="w-full min-h-[44px] rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white dose-press"
                    >
                        {saveMenuMutation.isPending ? 'Saving...' : "Save Tonight's Menu"}
                    </button>
                </div>
            </ModalShell>

            {/* Add Ephemeral Party Drink Modal */}
            <ModalShell
                isOpen={isAddDrinkOpen}
                onClose={() => setIsAddDrinkOpen(false)}
                title="ADD PARTY DRINK"
                subtitle="Scoped exclusively to this party and deleted when it closes."
                maxWidthClass="sm:max-w-lg"
            >
                <div className="p-5 space-y-4">
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        <input
                            type="text"
                            value={drinkName}
                            onChange={(e) => setDrinkName(e.target.value)}
                            placeholder="Drink name"
                            className="min-h-[42px] px-3 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white"
                        />
                        <input
                            type="text"
                            value={drinkGlass}
                            onChange={(e) => setDrinkGlass(e.target.value)}
                            placeholder="Glass type (e.g. Coupe)"
                            className="min-h-[42px] px-3 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white"
                        />
                    </div>
                    <input
                        type="text"
                        value={drinkDesc}
                        onChange={(e) => setDrinkDesc(e.target.value)}
                        placeholder="Short tasting description"
                        className="w-full min-h-[42px] px-3 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white"
                    />
                    <textarea
                        rows={2}
                        value={drinkSteps}
                        onChange={(e) => setDrinkSteps(e.target.value)}
                        placeholder="Preparation steps (one per line)"
                        className="w-full px-3 py-2 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white"
                    />

                    <div className="space-y-2">
                        <div className="text-xs font-bold text-zinc-300">Ingredients</div>
                        <div className="flex flex-col sm:flex-row gap-2">
                            <select
                                value={selectedIngId}
                                onChange={(e) => setSelectedIngId(e.target.value)}
                                className="flex-1 min-h-[40px] px-3 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white [color-scheme:dark]"
                            >
                                <option value="">Select ingredient...</option>
                                {allIngredients.map((i) => (
                                    <option key={i.id} value={i.id}>
                                        {i.name} ({i.abv}%)
                                    </option>
                                ))}
                            </select>
                            <div className="flex gap-2">
                                <input
                                    type="number"
                                    min={0.5}
                                    step={0.5}
                                    value={selectedIngCl}
                                    onChange={(e) => setSelectedIngCl(e.target.value)}
                                    className="w-24 sm:w-20 min-h-[40px] px-2.5 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white tabular-nums"
                                />
                                <button
                                    type="button"
                                    onClick={handleAddIngredient}
                                    className="flex-1 sm:flex-none min-h-[40px] px-3.5 rounded-xl bg-[#18181d] border border-white/10 text-xs font-bold text-white"
                                >
                                    Add
                                </button>
                            </div>
                        </div>

                        {drinkIngredients.length > 0 && (
                            <div className="flex flex-wrap gap-1.5 pt-1">
                                {drinkIngredients.map((ing, idx) => (
                                    <span
                                        key={`${ing.ingredientId}-${idx}`}
                                        className="text-xs px-2.5 py-1 rounded-full bg-[#0c0c0f] border border-white/10 text-zinc-200 inline-flex items-center gap-1.5"
                                    >
                                        {ing.name} · {ing.amountCl} cl
                                        <button
                                            type="button"
                                            onClick={() =>
                                                setDrinkIngredients((prev) => prev.filter((_, i) => i !== idx))
                                            }
                                            className="text-zinc-500 hover:text-red-400"
                                        >
                                            ×
                                        </button>
                                    </span>
                                ))}
                            </div>
                        )}
                    </div>

                    {drinkError && (
                        <div className="rounded-xl px-3.5 py-2 text-xs font-semibold bg-red-500/10 border border-red-500/30 text-red-300">
                            {drinkError}
                        </div>
                    )}

                    <button
                        type="button"
                        disabled={
                            createDrinkMutation.isPending ||
                            !drinkName.trim() ||
                            !drinkDesc.trim() ||
                            drinkIngredients.length === 0
                        }
                        onClick={() => createDrinkMutation.mutate()}
                        className="w-full min-h-[44px] rounded-full bg-red-600 hover:bg-red-500 disabled:opacity-50 text-xs font-extrabold text-white dose-press"
                    >
                        {createDrinkMutation.isPending ? 'Creating...' : 'Create Party Drink'}
                    </button>
                </div>
            </ModalShell>

            {/* Browse Catalog & Order at Bar Modal */}
            <ModalShell
                isOpen={isOrderCatalogOpen}
                onClose={() => setIsOrderCatalogOpen(false)}
                title="ORDER AT BAR"
                subtitle="Choose a cocktail to send directly to the Party Bartender."
                maxWidthClass="sm:max-w-lg"
            >
                <div className="p-5 space-y-4">
                    <input
                        type="text"
                        value={orderSearch}
                        onChange={(e) => setOrderSearch(e.target.value)}
                        placeholder="Search cocktails..."
                        className="w-full min-h-[42px] px-3.5 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white placeholder:text-zinc-500 focus:outline-none focus:border-red-500/60"
                    />
                    <div className="divide-y divide-white/[0.06] rounded-xl bg-[#0c0c0f] border border-white/[0.08] max-h-72 overflow-y-auto">
                        {[...party.partyDrinks, ...(orderCatalogPage?.items ?? [])].map((d) => (
                            <div
                                key={d.id}
                                className="px-4 py-3 flex items-center justify-between gap-3"
                            >
                                <div className="min-w-0">
                                    <div className="text-sm font-bold text-white truncate">{d.name}</div>
                                    <div className="text-[11px] text-zinc-400 tabular-nums">
                                        {d.abvPercent.toFixed(1)}% ABV · {formatVolume(d.totalVolumeCl, preferredUnit)}
                                    </div>
                                </div>
                                <button
                                    type="button"
                                    disabled={placeOrderMutation.isPending}
                                    onClick={() => placeOrderMutation.mutate({ drinkId: d.id })}
                                    className="min-h-[36px] px-3.5 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white shrink-0 dose-press"
                                >
                                    Order
                                </button>
                            </div>
                        ))}
                    </div>
                </div>
            </ModalShell>

            <ConfirmDialogModal
                isOpen={isCloseConfirmOpen}
                title="Close Party?"
                message="Closing this party will permanently delete all party-exclusive drinks and their images while preserving everyone's drink logs."
                confirmLabel="Close Party"
                isDestructive
                isLoading={closeMutation.isPending}
                onConfirm={() => closeMutation.mutate()}
                onCancel={() => setIsCloseConfirmOpen(false)}
            />

            {/* Browse Catalog & Order at Bar Modal */}
            <ModalShell
                isOpen={isOrderCatalogOpen}
                onClose={() => setIsOrderCatalogOpen(false)}
                title="ORDER AT BAR"
                subtitle="Choose a cocktail to send directly to the Party Bartender."
                maxWidthClass="sm:max-w-lg"
            >
                <div className="p-5 space-y-4">
                    <input
                        type="text"
                        value={orderSearch}
                        onChange={(e) => setOrderSearch(e.target.value)}
                        placeholder="Search cocktails..."
                        className="w-full min-h-[42px] px-3.5 rounded-xl bg-[#0c0c0f] border border-white/10 text-sm text-white placeholder:text-zinc-500 focus:outline-none focus:border-red-500/60"
                    />
                    <div className="divide-y divide-white/[0.06] rounded-xl bg-[#0c0c0f] border border-white/[0.08] max-h-72 overflow-y-auto">
                        {[...party.partyDrinks, ...(orderCatalogPage?.items ?? [])].map((d) => (
                            <div
                                key={d.id}
                                className="px-4 py-3 flex items-center justify-between gap-3"
                            >
                                <div className="min-w-0">
                                    <div className="text-sm font-bold text-white truncate">{d.name}</div>
                                    <div className="text-[11px] text-zinc-400 tabular-nums">
                                        {d.abvPercent.toFixed(1)}% ABV · {formatVolume(d.totalVolumeCl, preferredUnit)}
                                    </div>
                                </div>
                                <button
                                    type="button"
                                    disabled={placeOrderMutation.isPending}
                                    onClick={() => placeOrderMutation.mutate({ drinkId: d.id })}
                                    className="min-h-[36px] px-3.5 rounded-full bg-red-600 hover:bg-red-500 text-xs font-extrabold text-white shrink-0 dose-press"
                                >
                                    Order
                                </button>
                            </div>
                        ))}
                    </div>
                </div>
            </ModalShell>

            <ConfirmDialogModal
                isOpen={isLeaveConfirmOpen}
                title="Leave Party?"
                message="You can rejoin later with the party invite code if it is still open."
                confirmLabel="Leave"
                isDestructive
                isLoading={leaveMutation.isPending}
                onConfirm={() => leaveMutation.mutate()}
                onCancel={() => setIsLeaveConfirmOpen(false)}
            />
        </div>
    );
};
