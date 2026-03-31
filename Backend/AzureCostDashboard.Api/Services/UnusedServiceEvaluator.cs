namespace AzureCostDashboard.Api.Services;

public interface IUnusedServiceEvaluator
{
    void Evaluate(List<Models.AzureServiceDto> services);
}

public class UnusedServiceEvaluator : IUnusedServiceEvaluator
{
    private readonly int _thresholdDays;

    public UnusedServiceEvaluator(IConfiguration config)
    {
        _thresholdDays = config.GetValue("Azure:UnusedThresholdDays", 180);
    }

    /// <summary>
    /// Evaluates each service and sets IsUnused / UnusedReason based on heuristics.
    /// </summary>
    public void Evaluate(List<Models.AzureServiceDto> services)
    {
        foreach (var svc in services)
        {
            var (isUnused, reason) = EvaluateService(svc, _thresholdDays);
            if (isUnused)
            {
                svc.IsUnused = true;
                svc.UnusedReason = reason;
            }
        }
    }

    private static (bool IsUnused, string? Reason) EvaluateService(Models.AzureServiceDto svc, int thresholdDays)
    {
        // Rule 1: No activity beyond threshold and still costing money
        if (svc.LastActivityDate.HasValue && svc.MonthlyCost > 0)
        {
            var daysSinceActivity = (DateTime.UtcNow - svc.LastActivityDate.Value).TotalDays;
            if (daysSinceActivity > thresholdDays)
            {
                var months = (int)(daysSinceActivity / 30);
                return (true, $"No activity for {months} months but still generating ${svc.MonthlyCost:F2}/month in costs.");
            }
        }

        // Rule 2: Usage level explicitly "None" and has cost, with known last activity beyond threshold
        if (string.Equals(svc.UsageLevel, "None", StringComparison.OrdinalIgnoreCase)
            && svc.MonthlyCost > 0
            && svc.LastActivityDate.HasValue
            && (DateTime.UtcNow - svc.LastActivityDate.Value).TotalDays > thresholdDays)
        {
            return (true, $"Usage level is None and no activity for over {thresholdDays / 30} months. This resource costs ${svc.MonthlyCost:F2}/month.");
        }

        return (false, null);
    }
}
