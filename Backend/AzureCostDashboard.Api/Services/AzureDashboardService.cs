using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.Resources;

namespace AzureCostDashboard.Api.Services;

public interface IAzureDashboardService
{
    List<string> GetConfiguredSubscriptionIds();
    Task<List<Models.SubscriptionInfo>> GetSubscriptionInfosAsync();
    Task<Models.DashboardResponse> GetDashboardAsync(string? userToken = null, string? userSubscriptionId = null);
}

public class AzureDashboardService : IAzureDashboardService
{
    private readonly IConfiguration _config;
    private readonly ILogger<AzureDashboardService> _logger;
    private readonly IUnusedServiceEvaluator _unusedEvaluator;

    public AzureDashboardService(IConfiguration config, ILogger<AzureDashboardService> logger, IUnusedServiceEvaluator unusedEvaluator)
    {
        _config = config;
        _logger = logger;
        _unusedEvaluator = unusedEvaluator;
    }

    public List<string> GetConfiguredSubscriptionIds()
    {
        var raw = _config["Azure:SubscriptionIds"] ?? "";
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                  .Where(s => !string.IsNullOrWhiteSpace(s))
                  .ToList();
    }

    public async Task<List<Models.SubscriptionInfo>> GetSubscriptionInfosAsync()
    {
        var ids = GetConfiguredSubscriptionIds();
        var results = new List<Models.SubscriptionInfo>();

        try
        {
            var credential = new DefaultAzureCredential();
            var armClient = new ArmClient(credential);

            foreach (var id in ids)
            {
                try
                {
                    var sub = armClient.GetSubscriptionResource(
                        SubscriptionResource.CreateResourceIdentifier(id));
                    var data = await sub.GetAsync();
                    results.Add(new Models.SubscriptionInfo
                    {
                        Id = id,
                        Name = data.Value.Data.DisplayName ?? id
                    });
                }
                catch
                {
                    results.Add(new Models.SubscriptionInfo { Id = id, Name = id });
                }
            }
        }
        catch
        {
            // Fall back to IDs as names
            results = ids.Select(id => new Models.SubscriptionInfo { Id = id, Name = id }).ToList();
        }

        return results;
    }

    public async Task<Models.DashboardResponse> GetDashboardAsync(string? userToken = null, string? userSubscriptionId = null)
    {
        // Prefer user-provided subscription from the frontend dropdown
        var subscriptionId = userSubscriptionId;

        // Fall back to first configured subscription
        if (string.IsNullOrWhiteSpace(subscriptionId))
        {
            var ids = GetConfiguredSubscriptionIds();
            subscriptionId = ids.FirstOrDefault();
        }

        if (string.IsNullOrWhiteSpace(subscriptionId))
        {
            _logger.LogWarning("No subscription ID available. Returning mock data.");
            return GetMockDashboard();
        }

        try
        {
            List<Models.AzureServiceDto> services;
            Dictionary<string, decimal> costData;

            if (!string.IsNullOrWhiteSpace(userToken))
            {
                // Use the user's delegated token from frontend login
                _logger.LogInformation("Using user-provided Azure token for subscription {SubId}", subscriptionId);
                services = await GetResourcesViaRestAsync(userToken, subscriptionId);
                costData = await GetCostDataViaRestAsync(userToken, subscriptionId);
            }
            else
            {
                // Fall back to DefaultAzureCredential (az login)
                var credential = new DefaultAzureCredential();
                var armClient = new ArmClient(credential);
                var subscription = armClient.GetSubscriptionResource(
                    SubscriptionResource.CreateResourceIdentifier(subscriptionId));

                services = await GetResourcesAsync(subscription);
                costData = await GetCostDataAsync(credential, subscriptionId);
            }

            // Merge cost data into services
            foreach (var svc in services)
            {
                // Cost API returns types like "microsoft.compute/virtualmachines"
                var svcType = svc.Type.ToLowerInvariant();
                if (costData.TryGetValue(svcType, out var cost))
                {
                    svc.MonthlyCost = cost;
                }
            }

            // Evaluate unused-service heuristics (US2)
            _unusedEvaluator.Evaluate(services);

            var response = new Models.DashboardResponse
            {
                Services = services.OrderByDescending(s => s.MonthlyCost).ToList(),
                Categories = services
                    .GroupBy(s => s.Category)
                    .Select(g => new Models.ServiceCategoryDto
                    {
                        Name = g.Key.ToLowerInvariant().Replace(" ", "-"),
                        DisplayName = g.Key,
                        ServiceCount = g.Count()
                    })
                    .ToList(),
                TotalMonthlyCost = services.Sum(s => s.MonthlyCost),
                Currency = "USD",
                LastUpdated = DateTime.UtcNow,
                StatusMessage = "Connected to your Azure subscription."
            };

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch Azure data. Falling back to mock data.");
            var mock = GetMockDashboard();
            mock.StatusMessage = $"Could not connect to Azure ({ex.Message}). Showing demo data.";
            return mock;
        }
    }

    private async Task<List<Models.AzureServiceDto>> GetResourcesAsync(SubscriptionResource subscription)
    {
        var services = new List<Models.AzureServiceDto>();

        await foreach (var resource in subscription.GetGenericResourcesAsync(expand: "changedTime"))
        {
            var resType = resource.Data.ResourceType;
            var typeStr = resType.ToString();
            var typeShort = resType.Type ?? "Unknown";
            var category = CategorizeResource(typeStr, typeShort);

            services.Add(new Models.AzureServiceDto
            {
                Id = resource.Data.Id?.ToString() ?? Guid.NewGuid().ToString(),
                Name = resource.Data.Name,
                Type = typeStr,
                Category = category,
                Status = "Active",
                MonthlyCost = 0m,
                UsageLevel = "Unknown",
                LastActivityDate = resource.Data.ChangedOn?.UtcDateTime,
                Description = GetServiceDescription(typeShort)
            });
        }

        return services;
    }

    /// <summary>
    /// Fetch resources using a user-provided bearer token via REST API.
    /// </summary>
    private async Task<List<Models.AzureServiceDto>> GetResourcesViaRestAsync(string token, string subscriptionId)
    {
        var services = new List<Models.AzureServiceDto>();

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var url = $"https://management.azure.com/subscriptions/{subscriptionId}/resources?$expand=changedTime&api-version=2021-04-01";

        var response = await httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Resource list API returned {StatusCode}", response.StatusCode);
            return services;
        }

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);

        if (doc.RootElement.TryGetProperty("value", out var resources))
        {
            foreach (var res in resources.EnumerateArray())
            {
                var name = res.GetProperty("name").GetString() ?? "Unknown";
                var type = res.GetProperty("type").GetString() ?? "Unknown";
                var id = res.GetProperty("id").GetString() ?? "";
                var typeShort = type.Contains('/') ? type.Split('/').Last() : type;
                var category = CategorizeResource(type, typeShort);

                DateTime? changedTime = null;
                if (res.TryGetProperty("changedTime", out var ct) && ct.ValueKind == JsonValueKind.String)
                {
                    if (DateTime.TryParse(ct.GetString(), out var parsed))
                        changedTime = parsed.ToUniversalTime();
                }

                services.Add(new Models.AzureServiceDto
                {
                    Id = id,
                    Name = name,
                    Type = type,
                    Category = category,
                    Status = "Active",
                    MonthlyCost = 0m,
                    UsageLevel = "Unknown",
                    LastActivityDate = changedTime,
                    Description = GetServiceDescription(typeShort)
                });
            }
        }

        return services;
    }

    /// <summary>
    /// Fetch cost data using a user-provided bearer token via REST API.
    /// </summary>
    private async Task<Dictionary<string, decimal>> GetCostDataViaRestAsync(string token, string subscriptionId)
    {
        var costByType = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var url = $"https://management.azure.com/subscriptions/{subscriptionId}/providers/Microsoft.CostManagement/query?api-version=2023-11-01";

            var requestBody = new
            {
                type = "ActualCost",
                timeframe = "MonthToDate",
                dataset = new
                {
                    granularity = "None",
                    aggregation = new
                    {
                        totalCost = new { name = "Cost", function = "Sum" }
                    },
                    grouping = new[]
                    {
                        new { type = "Dimension", name = "ResourceType" }
                    }
                }
            };

            var jsonBody = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            var response = await httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Cost API returned {StatusCode}", response.StatusCode);
                return costByType;
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("properties", out var props) &&
                props.TryGetProperty("rows", out var rows))
            {
                foreach (var row in rows.EnumerateArray())
                {
                    var elements = row.EnumerateArray().ToArray();
                    if (elements.Length >= 2 && elements[0].TryGetDecimal(out var cost))
                    {
                        var resourceType = elements[1].GetString() ?? "";
                        if (!string.IsNullOrEmpty(resourceType))
                        {
                            costByType[resourceType] = cost;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not fetch cost data via user token.");
        }

        return costByType;
    }

    private async Task<Dictionary<string, decimal>> GetCostDataAsync(
        DefaultAzureCredential credential, string subscriptionId)
    {
        var costByType = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Get an access token for Azure management API
            var tokenResult = await credential.GetTokenAsync(
                new Azure.Core.TokenRequestContext(new[] { "https://management.azure.com/.default" }));

            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", tokenResult.Token);

            var url = $"https://management.azure.com/subscriptions/{subscriptionId}/providers/Microsoft.CostManagement/query?api-version=2023-11-01";

            var requestBody = new
            {
                type = "ActualCost",
                timeframe = "MonthToDate",
                dataset = new
                {
                    granularity = "None",
                    aggregation = new
                    {
                        totalCost = new { name = "Cost", function = "Sum" }
                    },
                    grouping = new[]
                    {
                        new { type = "Dimension", name = "ResourceType" }
                    }
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Cost API returned {StatusCode}: {Body}", response.StatusCode, errorBody);
                return costByType;
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("properties", out var props) &&
                props.TryGetProperty("rows", out var rows))
            {
                foreach (var row in rows.EnumerateArray())
                {
                    var elements = row.EnumerateArray().ToArray();
                    if (elements.Length >= 2)
                    {
                        if (elements[0].TryGetDecimal(out var cost))
                        {
                            var resourceType = elements[1].GetString() ?? "";
                            if (!string.IsNullOrEmpty(resourceType))
                            {
                                costByType[resourceType] = cost;
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not fetch cost data from Cost Management API.");
        }

        return costByType;
    }

    private static string CategorizeResource(string fullType, string shortType)
    {
        var type = fullType.ToLowerInvariant();
        // Compute
        if (type.Contains("compute") || type.Contains("virtualmachine") || type.Contains("microsoft.web/sites") 
            || type.Contains("microsoft.web/serverfarms") || type.Contains("functions") || type.Contains("containerservice"))
            return "Compute";
        // Databases
        if (type.Contains("sql") || type.Contains("database") || type.Contains("documentdb") || type.Contains("cosmos") || type.Contains("cache"))
            return "Databases";
        // Storage
        if (type.Contains("storage"))
            return "Storage";
        // Networking
        if (type.Contains("network") || type.Contains("loadbalancer") || type.Contains("dns") || type.Contains("frontdoor") || type.Contains("cdn"))
            return "Networking";
        // Security
        if (type.Contains("keyvault") || type.Contains("managedidentity") || type.Contains("security") || type.Contains("azureactivedirectory"))
            return "Security";
        // Monitoring
        if (type.Contains("insights") || type.Contains("operationalinsights") || type.Contains("alertsmanagement") 
            || type.Contains("operationsmanagement") || type.Contains("monitor"))
            return "Monitoring";
        return "Other";
    }

    private static string GetServiceDescription(string resourceType)
    {
        var type = resourceType.ToLowerInvariant();
        return type switch
        {
            var t when t.Contains("virtualmachine") => "A virtual machine — like renting a computer in the cloud.",
            var t when t.Contains("web/sites") => "A platform for hosting web apps without managing servers.",
            var t when t.Contains("sql") => "A managed database that stores your application data in the cloud.",
            var t when t.Contains("storage") => "Cloud storage for files, logs, and data — like a hard drive in the cloud.",
            var t when t.Contains("keyvault") => "A secure place to store passwords, API keys, and certificates.",
            var t when t.Contains("cosmos") || t.Contains("documentdb") => "A globally distributed NoSQL database for modern apps.",
            var t when t.Contains("network") => "Networking infrastructure that connects your cloud resources.",
            var t when t.Contains("insight") || t.Contains("monitor") => "Monitoring tools that help you understand how your apps are performing.",
            _ => $"An Azure resource of type {resourceType}."
        };
    }

    private static Models.DashboardResponse GetMockDashboard()
    {
        var services = new List<Models.AzureServiceDto>
        {
            new()
            {
                Id = "vm-web-prod", Name = "Web Server VM",
                Type = "Microsoft.Compute/virtualMachines", Category = "Compute",
                Status = "Active", MonthlyCost = 142.56m, UsageLevel = "High",
                LastActivityDate = DateTime.UtcNow.AddHours(-1),
                Description = "A virtual machine that runs your website — like renting a computer in the cloud."
            },
            new()
            {
                Id = "sql-main", Name = "Main SQL Database",
                Type = "Microsoft.Sql/servers/databases", Category = "Databases",
                Status = "Active", MonthlyCost = 89.30m, UsageLevel = "Medium",
                LastActivityDate = DateTime.UtcNow.AddHours(-3),
                Description = "A managed database that stores your application data in the cloud."
            },
            new()
            {
                Id = "app-svc-staging", Name = "Staging App Service",
                Type = "Microsoft.Web/sites", Category = "Compute",
                Status = "Active", MonthlyCost = 54.75m, UsageLevel = "None",
                LastActivityDate = DateTime.UtcNow.AddDays(-45),
                IsUnused = true, UnusedReason = "No activity for 45 days but still generating costs.",
                Description = "A platform for hosting web apps without managing servers."
            },
            new()
            {
                Id = "storage-logs", Name = "Log Storage Account",
                Type = "Microsoft.Storage/storageAccounts", Category = "Storage",
                Status = "Active", MonthlyCost = 12.40m, UsageLevel = "Low",
                LastActivityDate = DateTime.UtcNow.AddDays(-10),
                Description = "Cloud storage for files, logs, and data — like a hard drive in the cloud."
            },
            new()
            {
                Id = "cosmos-legacy", Name = "Legacy Cosmos DB",
                Type = "Microsoft.DocumentDB/databaseAccounts", Category = "Databases",
                Status = "Active", MonthlyCost = 73.20m, UsageLevel = "None",
                LastActivityDate = DateTime.UtcNow.AddDays(-90),
                IsUnused = true, UnusedReason = "No activity for 90 days. This database may no longer be needed.",
                Description = "A globally distributed NoSQL database for modern apps.",
                DeprecationStatus = "Retiring", RetirementDate = new DateTime(2027, 6, 30),
                DeprecationMessage = "This Cosmos DB version is being retired.",
                LifecycleBadge = "Retiring 2027-Q2",
                LifecycleMessage = "Azure will retire this service version. Plan migration well in advance."
            },
            new()
            {
                Id = "func-notifications", Name = "Notification Functions",
                Type = "Microsoft.Web/sites", Category = "Compute",
                Status = "Active", MonthlyCost = 3.80m, UsageLevel = "Medium",
                LastActivityDate = DateTime.UtcNow.AddMinutes(-30),
                Description = "Serverless functions that run small pieces of code on demand.",
                AlternativeVersion = "Azure Functions v4 is available with improved performance."
            },
            new()
            {
                Id = "kv-secrets", Name = "Key Vault",
                Type = "Microsoft.KeyVault/vaults", Category = "Security",
                Status = "Active", MonthlyCost = 0.00m, UsageLevel = "High",
                LastActivityDate = DateTime.UtcNow,
                Description = "A secure place to store passwords, API keys, and certificates."
            }
        };

        return new Models.DashboardResponse
        {
            Services = services.OrderByDescending(s => s.MonthlyCost).ToList(),
            Categories = services
                .GroupBy(s => s.Category)
                .Select(g => new Models.ServiceCategoryDto
                {
                    Name = g.Key.ToLowerInvariant().Replace(" ", "-"),
                    DisplayName = g.Key,
                    ServiceCount = g.Count()
                })
                .ToList(),
            TotalMonthlyCost = services.Sum(s => s.MonthlyCost),
            Currency = "USD",
            LastUpdated = DateTime.UtcNow,
            StatusMessage = "Using demo data. Set Azure:SubscriptionId in appsettings to connect your account."
        };
    }
}
