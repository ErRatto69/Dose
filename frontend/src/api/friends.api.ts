import { axiosClient } from './axiosClient';
import type {
    FriendCodeInfo,
    FriendProfile,
    FriendsOverview,
    PendingFriendRequest,
} from '@/types';

export const friendsApi = {
    getOverview: async (): Promise<FriendsOverview> => {
        const res = await axiosClient.get<FriendsOverview>('/friends');
        return res.data;
    },

    getMyCode: async (): Promise<FriendCodeInfo> => {
        const res = await axiosClient.get<FriendCodeInfo>('/friends/my-code');
        return res.data;
    },

    regenerateMyCode: async (): Promise<FriendCodeInfo> => {
        const res = await axiosClient.post<FriendCodeInfo>('/friends/my-code/regenerate');
        return res.data;
    },

    sendRequestByCode: async (friendCode: string): Promise<PendingFriendRequest> => {
        const res = await axiosClient.post<PendingFriendRequest>('/friends/requests/by-code', {
            friendCode,
        });
        return res.data;
    },

    acceptRequest: async (friendshipId: string): Promise<void> => {
        await axiosClient.post(`/friends/${friendshipId}/accept`);
    },

    declineRequest: async (friendshipId: string): Promise<void> => {
        await axiosClient.post(`/friends/${friendshipId}/decline`);
    },

    blockUser: async (targetUserId: string): Promise<void> => {
        await axiosClient.post(`/friends/${targetUserId}/block`);
    },

    removeFriendship: async (friendshipId: string): Promise<void> => {
        await axiosClient.delete(`/friends/${friendshipId}`);
    },

    getFriendProfile: async (friendUserId: string): Promise<FriendProfile> => {
        const res = await axiosClient.get<FriendProfile>(`/friends/${friendUserId}/profile`);
        return res.data;
    },
};
