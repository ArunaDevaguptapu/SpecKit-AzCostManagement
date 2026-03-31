export interface SubscriptionInfo {
  id: string;
  name: string;
}

export interface AzureService {
  id: string;
  name: string;
  type: string;
  category: string;
  status: string;
  monthlyCost: number;
  currency: string;
  usageLevel: string;
  lastActivityDate: string | null;
  description: string;
  isUnused: boolean;
  unusedReason: string | null;
  deprecationStatus: string;
  retirementDate: string | null;
  deprecationMessage: string | null;
  alternativeVersion: string | null;
  lifecycleBadge: string | null;
  lifecycleMessage: string | null;
}

export interface CostEntry {
  serviceId: string;
  month: string;
  cost: number;
  currency: string;
}

export interface ServiceCategory {
  name: string;
  displayName: string;
  serviceCount: number;
}

export interface CostTrendPoint {
  month: string;
  totalCost: number;
  currency: string;
}

export interface CostTrend {
  points: CostTrendPoint[];
  direction: string;
  summary: string;
}

export interface DashboardResponse {
  services: AzureService[];
  categories: ServiceCategory[];
  costTrend: CostTrend | null;
  totalMonthlyCost: number;
  currency: string;
  lastUpdated: string;
  statusMessage: string | null;
}
