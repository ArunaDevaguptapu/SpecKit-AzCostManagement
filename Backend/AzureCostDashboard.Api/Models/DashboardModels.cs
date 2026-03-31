namespace AzureCostDashboard.Api.Models;

/// <summary>
/// Represents an Azure service running in the user's subscription.
/// </summary>
public class AzureServiceDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = "Active"; // Active, Inactive
    public decimal MonthlyCost { get; set; }
    public string Currency { get; set; } = "USD";
    public string UsageLevel { get; set; } = "High"; // High, Medium, Low, None
    public DateTime? LastActivityDate { get; set; }
    public string Description { get; set; } = string.Empty;

    // Unused-service flags (US2)
    public bool IsUnused { get; set; }
    public string? UnusedReason { get; set; }

    // Deprecation / lifecycle fields (US4)
    public string DeprecationStatus { get; set; } = "None"; // None, Retiring, Deprecated
    public DateTime? RetirementDate { get; set; }
    public string? DeprecationMessage { get; set; }
    public string? AlternativeVersion { get; set; }

    // Lifecycle badge (US4)
    public string? LifecycleBadge { get; set; }
    public string? LifecycleMessage { get; set; }
}

/// <summary>
/// Represents billing information for a service during a specific month.
/// </summary>
public class CostEntryDto
{
    public string ServiceId { get; set; } = string.Empty;
    public string Month { get; set; } = string.Empty; // e.g. "2026-03"
    public decimal Cost { get; set; }
    public string Currency { get; set; } = "USD";
}

/// <summary>
/// Groups related services for easier understanding.
/// </summary>
public class ServiceCategoryDto
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int ServiceCount { get; set; }
}

/// <summary>
/// A single data point in a cost trend series.
/// </summary>
public class CostTrendPointDto
{
    public string Month { get; set; } = string.Empty;
    public decimal TotalCost { get; set; }
    public string Currency { get; set; } = "USD";
}

/// <summary>
/// Cost trend summary for the dashboard.
/// </summary>
public class CostTrendDto
{
    public List<CostTrendPointDto> Points { get; set; } = new();
    public string Direction { get; set; } = "Steady"; // Increasing, Decreasing, Steady
    public string Summary { get; set; } = string.Empty;
}

/// <summary>
/// Subscription with its display name.
/// </summary>
public class SubscriptionInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// The consolidated dashboard response returned by GET /api/dashboard.
/// </summary>
public class DashboardResponse
{
    public List<AzureServiceDto> Services { get; set; } = new();
    public List<ServiceCategoryDto> Categories { get; set; } = new();
    public CostTrendDto? CostTrend { get; set; }
    public decimal TotalMonthlyCost { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    public string? StatusMessage { get; set; }
}
