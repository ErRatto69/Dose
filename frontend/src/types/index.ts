export type UserRole = 'Admin' | 'Bartender' | 'Drinker';
export type BiologicalSex = 'Male' | 'Female';
export type StomachState = 'Empty' | 'LightSnack' | 'FullMeal';

export type IngredientCategory =
    | 'Spirit'
    | 'Liqueur'
    | 'Wine'
    | 'Beer'
    | 'Mixer'
    | 'Syrup'
    | 'Garnish'
    | 'Pantry';

export type VolumeUnit = 'cl' | 'oz' | 'Cl' | 'Oz';
export type BacSafetyLevel = 'Sober' | 'Safe' | 'Caution' | 'Warning' | 'Critical';
export type MatchType = 'EXACT' | 'MISSING_ONE' | 'MISSING_TWO';

export interface PagedResult<T> {
    items: T[];
    totalCount: number;
    pageNumber: number;
    pageSize: number;
    totalPages: number;
    hasPreviousPage: boolean;
    hasNextPage: boolean;
}

export interface UserProfile {
    id: string;
    username: string;
    email: string;
    role: UserRole;
    weightKg: number;
    heightCm: number;
    sex: BiologicalSex;
    birthYear?: number;
    preferredUnit: VolumeUnit;
    isActive: boolean;
}

export interface RegistrationRequestItem {
    id: string;
    username: string;
    email: string;
    weightKg: number;
    heightCm: number;
    sex: BiologicalSex;
    birthYear?: number;
    requestNote?: string;
    clientIpAddress?: string;
    status: 'Pending' | 'Approved' | 'Rejected';
    createdAt: string;
}

export interface CreateRegistrationRequestPayload {
    username: string;
    email: string;
    password: string;
    weightKg: number;
    heightCm: number;
    sex: BiologicalSex;
    birthYear?: number | null;
    requestNote?: string;
    websiteUrl?: string;
}

export interface UpdateBiometricsRequest {
    weightKg: number;
    heightCm: number;
    sex: BiologicalSex;
    birthYear?: number | null;
    preferredUnit?: 'Cl' | 'Oz';
}

export interface CreateUserAdminRequest {
    username: string;
    email: string;
    password: string;
    role: UserRole;
    weightKg: number;
    heightCm: number;
    sex: BiologicalSex;
    birthYear?: number | null;
    preferredUnit: 'Cl' | 'Oz';
}

export interface UpdateUserAdminRequest {
    username: string;
    email: string;
    role: UserRole;
    weightKg: number;
    heightCm: number;
    sex: BiologicalSex;
    birthYear?: number | null;
    preferredUnit: 'Cl' | 'Oz';
    isActive: boolean;
    newPassword?: string | null;
}

export interface AuthResponse {
    accessToken: string;
    expiresInSeconds: number;
    user: UserProfile;
}

export interface Ingredient {
    id: string;
    name: string;
    category: IngredientCategory;
    subCategory: string;
    flavor?: string | null;
    abv: number;
    isAvailableInBar: boolean;
    description?: string;
    imageUrl?: string;
}

export interface IngredientSuggestion {
    id: string;
    name: string;
    category: IngredientCategory;
    subCategory: string;
    flavor?: string | null;
    abv: number;
    isAvailableInBar: boolean;
}

export interface CabinetStatus {
    userId: string;
    ingredients: Ingredient[];
}

export interface DrinkCatalogItem {
    id: string;
    name: string;
    description: string;
    glassType?: string;
    imageUrl?: string;
    totalVolumeCl: number;
    abvPercent: number;
    bottleScore1To10: number;
    averageRating: number;
    reviewCount: number;
    isPublished: boolean;
    createdByUserId?: string | null;
    isLockedByCreator?: boolean;
    canEdit?: boolean;
    canDelete?: boolean;
    estimatedKcal?: number;
    tasteProfile?: TasteProfile | null;
}

export interface DrinkIngredientDetail {
    ingredientId: string;
    name: string;
    category: IngredientCategory;
    subCategory: string;
    flavor?: string | null;
    abv: number;
    amountCl: number;
    amountOz: number;
    displayUnitNote?: string;
    isOptional: boolean;
    sortOrder: number;
}

export interface DrinkMetrics {
    totalVolumeCl: number;
    totalVolumeOz: number;
    abvPercent: number;
    pureAlcoholGrams: number;
    bottleScore1To10: number;
    bottleVisualRating: number;
    estimatedKcal?: number;
}

export interface DrinkDetail {
    id: string;
    name: string;
    description: string;
    glassType?: string;
    imageUrl?: string;
    preparationSteps: string[];
    metrics: DrinkMetrics;
    averageRating: number;
    reviewCount: number;
    ingredients: DrinkIngredientDetail[];
    createdByUserId?: string | null;
    isLockedByCreator?: boolean;
    canEdit?: boolean;
    canDelete?: boolean;
    tasteProfile?: TasteProfile | null;
    preparationStyle?: string | null;
}

export interface ReviewItem {
    id: string;
    drinkId: string;
    drinkName: string;
    userId: string;
    username: string;
    rating: number;
    comment?: string;
    createdAt: string;
}

export interface MissingIngredient {
    id: string;
    name: string;
    category: string;
    subCategory: string;
    flavor?: string | null;
}

export interface TasteProfile {
    sweet: number;
    sour: number;
    bitter: number;
    boozy: number;
    refreshing: number;
}

export interface IngredientSubstitute {
    missingIngredientId: string;
    missingIngredientName: string;
    substituteIngredientId: string;
    substituteIngredientName: string;
    compatibility: 'High' | 'Medium' | string;
    note?: string | null;
}

export interface DrinkMatchResult {
    drinkId: string;
    name: string;
    imageUrl?: string;
    cachedAbv: number;
    bottleScore1To10: number;
    matchType: MatchType;
    matchPercentage: number;
    missingIngredients: MissingIngredient[];
    optionalMissingGarnishes: string[];
    matchSummaryBadge: string;
    suggestedSubstitutes?: IngredientSubstitute[];
}

export interface CustomIngredientDose {
    ingredientId: string;
    amountCl: number;
}

export interface LogDrinkRequest {
    consumedAt?: string;
    notes?: string;
    customComponents?: CustomIngredientDose[];
    stomachState?: StomachState;
}

export interface BacTimelinePoint {
    timestamp: string;
    bacGramsPerDl: number;
    bacGramsPerLiter: number;
}

export interface LoggedDrinkComponent {
    ingredientId?: string | null;
    name: string;
    category: IngredientCategory | string;
    abv: number;
    amountCl: number;
}

export interface DrinkEvent {
    logId: string;
    drinkName: string;
    consumedAt: string;
    pureAlcoholGrams: number;
    totalVolumeCl?: number;
    effectiveAbv?: number;
    notes?: string | null;
    components?: LoggedDrinkComponent[];
    stomachState?: StomachState;
    totalKcal?: number;
}

export interface WaterEvent {
    id: string;
    amountCl: number;
    consumedAt: string;
}

export interface BacStatus {
    userId: string;
    calculatedAt: string;
    currentBacGramsPerDl: number;
    currentBacGramsPerLiter: number;
    safetyLevel: BacSafetyLevel;
    safetyMessage: string;
    estimatedSoberAt?: string;
    totalAlcoholGramsLast12h: number;
    activeLogsLast12h: DrinkEvent[];
    timeline: BacTimelinePoint[];
    hangoverRiskPercent: number;
    responsibleDrinkingScore: number;
    totalKcalLast12h: number;
    totalWaterClLast12h: number;
    waterLogsCountLast12h: number;
    activeWaterLogsLast12h?: WaterEvent[];
}

export interface DrinkLogResponse {
    logId: string;
    drinkNameSnapshot: string;
    isCustomized: boolean;
    consumedAt: string;
    loggedMetrics: {
        totalVolumeCl: number;
        effectiveAbv: number;
        pureAlcoholGrams: number;
        bottleScore1To10: number;
    };
    updatedBacStatus: BacStatus;
}

export interface UpdateDrinkLogRequest {
    customName?: string;
    consumedAt?: string;
    notes?: string;
    components?: CustomIngredientDose[];
    stomachState?: StomachState;
}

export interface RankingTier {
    id: string;
    name: string;
    tierOrder: number;
    minPureAlcoholGrams: number;
    minPureAlcoholCl: number;
    badgeIcon: string;
    colorHex: string;
}

export interface MonthlyBadge {
    key: string;
    title: string;
    description: string;
    category: string;
    icon: string;
    tone: string;
    isEarned: boolean;
    currentProgress: number;
    targetProgress: number;
}

export interface MonthlyBadgesResponse {
    period: string;
    resetsAtUtc: string;
    badges: MonthlyBadge[];
}

export interface AchievementPassportItem {
    key: string;
    title: string;
    subtitle: string;
    description: string;
    category: string;
    icon: string;
    isUnlocked: boolean;
    unlockedAtUtc?: string | null;
    currentProgress: number;
    targetProgress: number;
    progressPercent: number;
}

export interface AchievementPassportResponse {
    unlockedCount: number;
    totalCount: number;
    achievements: AchievementPassportItem[];
}

export interface LeaderboardEntry {
    rank: number;
    userId: string;
    username: string;
    drinksCount: number;
    monthlyPureAlcoholGrams: number;
    monthlyPureAlcoholCl: number;
    currentTier: RankingTier;
    nextTierProgressPercent: number;
    gramsToNextTier: number;
    monthlyBadges?: MonthlyBadge[];
}

export interface MonthlyLeaderboardResponse {
    period: string;
    resetsAt: string;
    entries: LeaderboardEntry[];
}

export interface AdminUserBacOverview {
    id: string;
    username: string;
    currentBacGramsPerLiter: number;
    safetyLevel: BacSafetyLevel;
    estimatedSoberAt?: string;
    totalDrinksLast12h: number;
}

export interface AdminBacOverviewPagedResponse extends PagedResult<AdminUserBacOverview> {
    criticalCount: number;
}

export interface LogCustomDrinkRequest {
    customName?: string;
    consumedAt?: string;
    notes?: string;
    components: CustomIngredientDose[];
    stomachState?: StomachState;
}

export interface CreateIngredientRequest {
    name: string;
    category: IngredientCategory;
    subCategory: string;
    flavor?: string | null;
    abv: number;
    isAvailableInBar?: boolean;
    description?: string;
}

export interface CreateDrinkIngredientInput {
    ingredientId: string;
    amountCl: number;
    displayUnitNote?: string;
    isOptional: boolean;
    sortOrder: number;
}

export interface CreateDrinkRequest {
    name: string;
    description: string;
    glassType?: string;
    imageUrl?: string;
    isLockedByCreator?: boolean;
    preparationSteps: string[];
    ingredients: CreateDrinkIngredientInput[];
}

export interface UpdateDrinkRequest {
    name: string;
    description: string;
    glassType?: string;
    imageUrl?: string;
    isLockedByCreator?: boolean;
    preparationSteps: string[];
    ingredients: CreateDrinkIngredientInput[];
}

export interface CocktailDbSyncStatus {
    isRunning: boolean;
    currentLetter: string;
    processedDrinks: number;
    newDrinksAdded: number;
    existingDrinksUpdated: number;
    imagesDownloaded: number;
    failedImages: number;
    lastError?: string | null;
    startedAt?: string | null;
    completedAt?: string | null;
}

// ==========================================
// Social Graph, Notifications & Friend Profiles
// ==========================================
export interface FriendCodeInfo {
    friendCode: string;
    updatedAtUtc: string;
}

export interface FriendSummary {
    friendshipId: string;
    userId: string;
    username: string;
    friendsSinceUtc: string;
}

export interface PendingFriendRequest {
    friendshipId: string;
    userId: string;
    username: string;
    requestedAtUtc: string;
    isIncoming: boolean;
}

export interface FriendsOverview {
    friends: FriendSummary[];
    incomingRequests: PendingFriendRequest[];
    outgoingRequests: PendingFriendRequest[];
}

export interface FriendPublicReview {
    reviewId: string;
    drinkId: string;
    drinkName: string;
    drinkImageUrl?: string | null;
    rating: number;
    comment?: string | null;
    createdAt: string;
}

export interface FriendProfile {
    userId: string;
    username: string;
    memberSinceUtc: string;
    friendsSinceUtc: string;
    passport: AchievementPassportResponse;
    earnedMonthlyBadges: MonthlyBadge[];
    totalReviewsCount: number;
    recentReviews: FriendPublicReview[];
}

export type NotificationType =
    | 'FriendRequestReceived'
    | 'FriendRequestAccepted'
    | 'PartyInviteReceived'
    | 'PartyBartenderAssigned'
    | 'PartyBartenderRevoked'
    | 'PartyOrderPlaced'
    | 'PartyOrderPreparing'
    | 'PartyOrderReady'
    | 'PartyOrderServed'
    | 'PartyOrderCancelled'
    | 'PartyClosed';

export interface NotificationItem {
    id: string;
    type: NotificationType;
    title: string;
    body: string;
    payloadJson?: string | null;
    isRead: boolean;
    createdAt: string;
    readAtUtc?: string | null;
}

export interface NotificationsPage {
    items: NotificationItem[];
    totalCount: number;
    unreadCount: number;
    pageNumber: number;
    pageSize: number;
}

// ==========================================
// Party Mode & Live Bar
// ==========================================
export type PartyStatus = 'Scheduled' | 'Active' | 'Closed';
export type PartyRole = 'Guest' | 'Bartender' | 'Host';
export type PartyParticipantStatus = 'Invited' | 'Joined' | 'Left' | 'Removed';

export interface PartySummary {
    id: string;
    name: string;
    description?: string | null;
    status: PartyStatus;
    hostUserId: string;
    hostUsername: string;
    myRole: PartyRole;
    myStatus: PartyParticipantStatus;
    joinedParticipantsCount: number;
    maxParticipants: number;
    scheduledStartUtc?: string | null;
    startedAtUtc?: string | null;
    closedAtUtc?: string | null;
    lastActivityAtUtc: string;
}

export interface PartyParticipant {
    userId: string;
    username: string;
    role: PartyRole;
    status: PartyParticipantStatus;
    shareSafetyStatusWithBartender: boolean;
    joinedAtUtc?: string | null;
}

export interface PartyFeaturedDrink {
    drinkId: string;
    name: string;
    description: string;
    glassType?: string | null;
    imageUrl?: string | null;
    cachedTotalVolumeCl: number;
    cachedAbv: number;
    cachedBottleScore: number;
    estimatedKcal: number;
    isPartyExclusive: boolean;
    displayOrder: number;
    curatedNote?: string | null;
}

export interface PartyDetail {
    id: string;
    name: string;
    description?: string | null;
    status: PartyStatus;
    inviteCode?: string | null;
    hostUserId: string;
    hostUsername: string;
    myRole: PartyRole;
    myStatus: PartyParticipantStatus;
    shareSafetyStatusWithBartender: boolean;
    maxParticipants: number;
    scheduledStartUtc?: string | null;
    startedAtUtc?: string | null;
    closedAtUtc?: string | null;
    lastActivityAtUtc: string;
    participants: PartyParticipant[];
    featuredMenu: PartyFeaturedDrink[];
    partyDrinks: DrinkCatalogItem[];
}

export interface CreatePartyRequest {
    name: string;
    description?: string;
    scheduledStartUtc?: string | null;
    maxParticipants?: number;
}

export interface FeaturedMenuItemInput {
    drinkId: string;
    curatedNote?: string | null;
}

export type PartyOrderStatus = 'Pending' | 'Preparing' | 'Ready' | 'Served' | 'Cancelled';

export interface PartyOrderIngredient {
    name: string;
    amountCl: number;
    displayUnitNote?: string | null;
    isOptional: boolean;
}

export interface PartyOrder {
    id: string;
    partyId: string;
    guestUserId: string;
    guestUsername: string;
    drinkId?: string | null;
    drinkName: string;
    drinkImageUrl?: string | null;
    glassType?: string | null;
    preparationSteps: string[];
    ingredients: PartyOrderIngredient[];
    notes?: string | null;
    status: PartyOrderStatus;
    guestSafetyLevel?: BacSafetyLevel | null;
    isSafetyHidden: boolean;
    autoLoggedDrinkLogId?: string | null;
    createdAt: string;
    servedAtUtc?: string | null;
}

export interface PartyLeaderboardEntry {
    rank: number;
    userId: string;
    username: string;
    role: PartyRole;
    drinksCount: number;
    totalVolumeCl: number;
    totalPureAlcoholGrams: number;
    lastDrinkAtUtc?: string | null;
}

export interface PartyLeaderboardResponse {
    partyId: string;
    windowStartUtc?: string | null;
    windowEndUtc?: string | null;
    totalPartyDrinks: number;
    totalPartyVolumeCl: number;
    entries: PartyLeaderboardEntry[];
}

// ==========================================
// Batch Calculator & Group Batch Planner
// ==========================================
export type BatchMode = 'Random' | 'Friends';

export interface BatchRecommendRequest {
    mode: BatchMode;
    headcount: number;
    useMyCabinetOnly: boolean;
    friendUserIds?: string[];
}

export interface BatchScaledIngredient {
    name: string;
    category: string;
    singleServingCl: number;
    batchTotalCl: number;
    displayUnitNote?: string | null;
    isOptional: boolean;
}

export interface BatchDrinkRecommendation {
    drinkId: string;
    name: string;
    imageUrl?: string | null;
    glassType?: string | null;
    preparationStyle: string;
    cachedAbv: number;
    servings: number;
    preDilutionVolumeCl: number;
    dilutionWaterCl: number;
    totalBatchVolumeCl: number;
    matchScore: number;
    matchReasons: string[];
    scaledIngredients: BatchScaledIngredient[];
}

export interface BatchRecommendResponse {
    mode: BatchMode;
    headcount: number;
    usedCabinetFilter: boolean;
    friendsAnalyzedCount: number;
    groupTasteHighlights: string[];
    recommendations: BatchDrinkRecommendation[];
}

export type RouletteStrengthTier = 'All' | 'Light' | 'Medium' | 'Strong';

export interface RouletteResponse {
    winner: DrinkCatalogItem | null;
    reelCandidates: DrinkCatalogItem[];
    totalMatchingCount: number;
}