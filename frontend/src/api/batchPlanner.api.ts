import { axiosClient } from './axiosClient';
import type { BatchRecommendRequest, BatchRecommendResponse } from '@/types';

export const batchPlannerApi = {
    recommend: async (payload: BatchRecommendRequest): Promise<BatchRecommendResponse> => {
        const res = await axiosClient.post<BatchRecommendResponse>('/batch-planner/recommend', payload);
        return res.data;
    },
};
