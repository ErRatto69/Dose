export const queryKeys = {
    bac: {
        me: () => ['my-bac-status'] as const,
        adminOverview: (page: number, search?: string) =>
            ['admin', 'users', 'bac-overview', { page, search: search || '' }] as const,
    },
    leaderboard: {
        monthly: (period?: string) =>
            period ? (['monthly-leaderboard', period] as const) : (['monthly-leaderboard'] as const),
    },
    gamification: {
        monthlyBadges: () => ['badges', 'monthly'] as const,
        passport: () => ['achievements', 'passport'] as const,
    },
    friends: {
        all: () => ['friends'] as const,
        list: () => ['friends', 'list'] as const,
        myCode: () => ['friends', 'my-code'] as const,
        profile: (userId: string) => ['friends', 'profile', userId] as const,
    },
    notifications: {
        all: () => ['notifications'] as const,
        list: (page: number, unreadOnly = false) =>
            ['notifications', 'list', { page, unreadOnly }] as const,
    },
    parties: {
        all: () => ['parties'] as const,
        list: () => ['parties', 'list'] as const,
        detail: (partyId: string) => ['parties', 'detail', partyId] as const,
        orders: (partyId: string) => ['parties', 'orders', partyId] as const,
        leaderboard: (partyId: string) => ['parties', 'leaderboard', partyId] as const,
    },
};
