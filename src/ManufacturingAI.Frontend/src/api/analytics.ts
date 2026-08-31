import { apiClient, extractData } from "./client";
import type {
  AnalyticsOverview,
  AnalyticsRange,
  ConfidenceDistribution,
  DailyQueryCount,
  RecentQuery,
  RerankImpact,
  TopQuery,
} from "@/types";

export const analyticsApi = {
  overview: (rangeType: AnalyticsRange) =>
    apiClient
      .get<{ data: AnalyticsOverview }>("/v1/analytics/overview", {
        params: { rangeType },
      })
      .then(extractData),

  topQueries: (rangeType: AnalyticsRange, top = 10) =>
    apiClient
      .get<{ data: TopQuery[] }>("/v1/analytics/top-queries", {
        params: { rangeType, top: String(top) },
      })
      .then(extractData),

  confidenceDistribution: (rangeType: AnalyticsRange) =>
    apiClient
      .get<{ data: ConfidenceDistribution }>(
        "/v1/analytics/confidence-distribution",
        { params: { rangeType } }
      )
      .then(extractData),

  queryTrend: (rangeType: AnalyticsRange) =>
    apiClient
      .get<{ data: DailyQueryCount[] }>("/v1/analytics/query-trend", {
        params: { rangeType },
      })
      .then(extractData),

  recentQueries: (rangeType: AnalyticsRange, top = 20) =>
    apiClient
      .get<{ data: RecentQuery[] }>("/v1/analytics/recent-queries", {
        params: { rangeType, top: String(top) },
      })
      .then(extractData),

  rerankImpact: (rangeType: AnalyticsRange) =>
    apiClient
      .get<{ data: RerankImpact }>("/v1/analytics/rerank-impact", {
        params: { rangeType },
      })
      .then(extractData),

  // Deletes the tenant's whole query history (all ranges, not just the selected one).
  // Resolves to the number of rows removed. TenantAdmin only.
  clearQueryLogs: () =>
    apiClient
      .delete<{ data: number }>("/v1/analytics/query-logs")
      .then(extractData),
};
