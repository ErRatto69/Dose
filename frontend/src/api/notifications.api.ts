import { axiosClient } from './axiosClient';
import type { NotificationsPage } from '@/types';

export const notificationsApi = {
    getNotifications: async (pageNumber = 1, pageSize = 20, unreadOnly = false): Promise<NotificationsPage> => {
        const res = await axiosClient.get<NotificationsPage>('/notifications', {
            params: { pageNumber, pageSize, unreadOnly },
        });
        return res.data;
    },

    markAsRead: async (id: string): Promise<void> => {
        await axiosClient.post(`/notifications/${id}/read`);
    },

    markAllAsRead: async (): Promise<void> => {
        await axiosClient.post('/notifications/read-all');
    },
};
