import { axiosClient } from './axiosClient';
import type {
    CreateDrinkRequest,
    CreatePartyRequest,
    DrinkCatalogItem,
    FeaturedMenuItemInput,
    PartyDetail,
    PartyLeaderboardResponse,
    PartyOrder,
    PartyOrderStatus,
    PartyRole,
    PartySummary,
} from '@/types';

export const partiesApi = {
    getParties: async (): Promise<PartySummary[]> => {
        const res = await axiosClient.get<PartySummary[]>('/parties');
        return res.data;
    },

    createParty: async (payload: CreatePartyRequest): Promise<PartySummary> => {
        const res = await axiosClient.post<PartySummary>('/parties', payload);
        return res.data;
    },

    updateParty: async (partyId: string, payload: { name: string; description?: string }): Promise<void> => {
        await axiosClient.put(`/parties/${partyId}`, payload);
    },

    getPartyDetail: async (partyId: string): Promise<PartyDetail> => {
        const res = await axiosClient.get<PartyDetail>(`/parties/${partyId}`);
        return res.data;
    },

    getPartyLeaderboard: async (partyId: string): Promise<PartyLeaderboardResponse> => {
        const res = await axiosClient.get<PartyLeaderboardResponse>(`/parties/${partyId}/leaderboard`);
        return res.data;
    },

    activateParty: async (partyId: string): Promise<void> => {
        await axiosClient.post(`/parties/${partyId}/activate`);
    },

    closeParty: async (partyId: string): Promise<void> => {
        await axiosClient.post(`/parties/${partyId}/close`);
    },

    inviteFriends: async (partyId: string, friendUserIds: string[]): Promise<void> => {
        await axiosClient.post(`/parties/${partyId}/invite`, { friendUserIds });
    },

    joinByCode: async (
        inviteCode: string,
        shareSafetyStatusWithBartender = true
    ): Promise<{ partyId: string; name: string; status: string }> => {
        const res = await axiosClient.post<{ partyId: string; name: string; status: string }>(
            '/parties/join-by-code',
            { inviteCode, shareSafetyStatusWithBartender }
        );
        return res.data;
    },

    respondInvite: async (
        partyId: string,
        accept: boolean,
        shareSafetyStatusWithBartender = true
    ): Promise<void> => {
        await axiosClient.post(`/parties/${partyId}/respond`, {
            accept,
            shareSafetyStatusWithBartender,
        });
    },

    updatePrivacy: async (partyId: string, shareSafetyStatusWithBartender: boolean): Promise<void> => {
        await axiosClient.put(`/parties/${partyId}/privacy`, { shareSafetyStatusWithBartender });
    },

    leaveParty: async (partyId: string): Promise<void> => {
        await axiosClient.post(`/parties/${partyId}/leave`);
    },

    assignRole: async (partyId: string, targetUserId: string, role: PartyRole): Promise<void> => {
        await axiosClient.put(`/parties/${partyId}/participants/${targetUserId}/role`, { role });
    },

    removeParticipant: async (partyId: string, targetUserId: string): Promise<void> => {
        await axiosClient.delete(`/parties/${partyId}/participants/${targetUserId}`);
    },

    regenerateInviteCode: async (partyId: string): Promise<{ inviteCode: string }> => {
        const res = await axiosClient.post<{ inviteCode: string }>(
            `/parties/${partyId}/invite-code/regenerate`
        );
        return res.data;
    },

    updateFeaturedMenu: async (partyId: string, items: FeaturedMenuItemInput[]): Promise<void> => {
        await axiosClient.put(`/parties/${partyId}/featured-menu`, { items });
    },

    autoSuggestFeaturedMenu: async (partyId: string): Promise<FeaturedMenuItemInput[]> => {
        const res = await axiosClient.post<FeaturedMenuItemInput[]>(
            `/parties/${partyId}/featured-menu/auto-suggest`
        );
        return res.data;
    },

    createPartyDrink: async (partyId: string, payload: CreateDrinkRequest): Promise<DrinkCatalogItem> => {
        const res = await axiosClient.post<DrinkCatalogItem>(`/parties/${partyId}/drinks`, payload);
        return res.data;
    },

    uploadPartyDrinkImage: async (partyId: string, file: File): Promise<{ imageUrl: string }> => {
        const formData = new FormData();
        formData.append('file', file);
        const { data } = await axiosClient.post<{ imageUrl: string }>(
            `/parties/${partyId}/drinks/upload-image`,
            formData,
            { headers: { 'Content-Type': 'multipart/form-data' } }
        );
        return data;
    },

    deletePartyDrink: async (partyId: string, drinkId: string): Promise<void> => {
        await axiosClient.delete(`/parties/${partyId}/drinks/${drinkId}`);
    },

    getOrders: async (partyId: string): Promise<PartyOrder[]> => {
        const res = await axiosClient.get<PartyOrder[]>(`/parties/${partyId}/orders`);
        return res.data;
    },

    placeOrder: async (partyId: string, drinkId: string, notes?: string): Promise<PartyOrder> => {
        const res = await axiosClient.post<PartyOrder>(`/parties/${partyId}/orders`, {
            drinkId,
            notes,
        });
        return res.data;
    },

    updateOrderStatus: async (
        partyId: string,
        orderId: string,
        status: PartyOrderStatus
    ): Promise<PartyOrder> => {
        const res = await axiosClient.patch<PartyOrder>(
            `/parties/${partyId}/orders/${orderId}/status`,
            { status }
        );
        return res.data;
    },
};
