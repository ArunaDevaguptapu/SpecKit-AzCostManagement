# Implementation Plan: Azure Cost Monitor Dashboard

**Feature**: Azure Cost Monitor Dashboard  
**Feature Branch**: `001-cost-dashboard`  
**Created**: March 29, 2026  
**Status**: Draft  

## TL;DR

Build a lean, educational web dashboard using **Angular + .NET C#** that helps Azure beginners understand their costs. MVP spans all 5 user stories: show services and costs, highlight unused services, provide explanations, surface deprecation awareness, and display cost trends. Focused on core functionality first; educational content (tutorials, etc.) deferred to v2. Development environment only for v1.

## Demo-First Implementation Note

- This is a learning/demo website, not a production system.
- Logic will be simplified where possible.
- Some data may be mocked or approximated.
- The primary goal is clarity and education, not completeness or scale.

## Demo Execution Plan (v1-demo)

For v1-demo, this section overrides the detailed phase-based plan below.

- Build one single-page dashboard UI.
- Build one minimal backend API.
- Use simplified unused-service logic (no Azure Monitor metrics).
- Use simplified deprecation/version awareness; static or manually curated data is acceptable.
- Cost data may be real or mocked, depending on demo needs and data availability.
- Exclude CI/CD and production hardening; keep testing minimal and focused on core demo flows.

## Architecture

### Three-Tier Design
```
┌─────────────────────────────────────────────┐
│  Frontend: Angular Dashboard                │
│  - Service list UI                          │
│  - Cost visualization                       │
│  - Trend charts                             │
│  - Service detail panels                    │
└──────────────┬──────────────────────────────┘
               │ HTTP/REST
┌──────────────▼──────────────────────────────┐
│  Backend: .NET C# Web API                   │
│  - Azure Cost Management API client         │
│  - Cost data aggregation & transformation   │
│  - Service lifecycle data integration       │
│  - User authentication & session mgmt       │
└──────────────┬──────────────────────────────┘
               │ Azure REST APIs + Local cache
┌──────────────▼──────────────────────────────┐
│  Data Layer                                 │
│  - Azure Cost Management API (read-only)    │
│  - Azure Service Health / Roadmap (public)  │
│  - Local cost cache (JSON/DB)               │
└─────────────────────────────────────────────┘
```

### Technology Stack

| Layer | Technology | Justification |
|-------|------------|---------------|
| **Frontend** | Angular + TypeScript | Strong component model, good for dashboard; educational reference implementation |
| **Backend** | .NET 8 C# | Native Azure SDK support, high performance, beginner-friendly |
| **API Client** | Azure SDK for .NET | Official, maintained, comprehensive Azure integration |
| **Data Caching** | In-memory + JSON files (dev) | No external DB needed for v1 learning tool |
| **UI Framework** | Angular Material or Bootstrap | Clean, beginner-friendly UI components |
| **Charts** | Chart.js or ng2-charts | Simple trend visualization without heavy dependencies |
| **Hosting** | Local development (v1) | Docker image possible for sharing; Azure App Service in v2 |

## Implementation Steps

### Phase 1: Project Setup & Core Infrastructure

**Goal**: Establish scaffolding and Azure connectivity foundation

1. **Create project structure**
   - Create Angular project: `ng new azure-cost-dashboard --routing`
   - Create .NET API project: `dotnet new webapi -n AzureCostDashboard.API`
   - Establish folder structure (src/, docs/, tests/, etc.)
   - Create .gitignore, README, environment configs

2. **Setup .NET backend**
   - Install Azure SDK NuGet packages: `Azure.Identity`, `Azure.ResourceManager.CostManagement`
   - Create appsettings.json with Azure config and credentials validation
   - Setup dependency injection container
   - Implement service layer for Azure API interaction
   - Create models: `AzureService`, `CostData`, `ServiceLifecycle`
   - Add CORS configuration for Angular frontend
   - Create basic health check endpoint

3. **Setup Angular frontend**
   - Install Angular Material or Bootstrap
   - Create service module structure
   - Create HTTP client service to communicate with backend API
   - Setup environment config (dev API URL)
   - Create routing structure (dashboard, service-detail, etc.)
   - Setup error handling interceptor

4. **Environment configuration**
   - Create `appsettings.Development.json` with test Azure credentials
   - Environment-specific config loading (dev/prod)
   - Validation that Azure credentials are present and valid
   - Dependency injection setup for Azure clients

**Dependencies**: None (Phase 1 is foundational)  
**Deliverable**: Running Angular app connecting to running .NET API; Azure authentication working

---

### Phase 2: Azure Services List & Cost Display (Story 1)

**Goal**: Core feature—display all services with costs sorted by expense

1. **Backend: Azure Cost Management Integration**
   - Create `AzureCostService` class to fetch:
     - List of services in subscription (via Resource Manager)
     - Monthly cost estimate from Cost Management API
     - Service status (active/inactive)
   - Endpoint: `GET /api/services` → returns list of services with costs
   - Implement cost data caching (in-memory, refresh daily)
   - Error handling for missing/delayed Azure data
   - Transform Azure API responses into clean models

2. **Backend: Service Aggregation Logic**
   - Aggregate costs by service type
   - Calculate total monthly cost
   - Sort by cost descending
   - Build service descriptions (localized from Azure data)
   - Handle edge cases: free tier, new services, zero costs

3. **Frontend: Service List Component**
   - Create Service List component showing:
     - Service name, icon, brief description
     - Monthly cost (prominently displayed)
     - Status indicator (active/low/unused)
     - Service category badge
   - Implement sort functionality (by cost, by name, by status)
   - Responsive grid layout (works on 1024px+ screens)
   - Display data loading states and empty states

4. **Frontend: Service Detail View**
   - Click on service → show detail panel
   - Display full cost, status, last activity date
   - Show explanation of cost ("This is what you'll pay next month...")
   - Link to service detail view

5. **Styling & UX**
   - Color coding: high cost = red/orange, unused = gray/yellow
   - Clear visual hierarchy
   - Loading spinners and success confirmations
   - Error messages that explain what to do

**Dependencies**: Depends on Phase 1 (infrastructure)  
**Parallel with**: None (blocking feature)  
**Deliverable**: Dashboard shows all services sorted by cost, user can click for details

---

### Phase 3: Identify Unused Services (Story 2)

**Goal**: Highlight services with low/no usage that still incur costs

1. **Backend: Usage Detection Logic**
   - Fetch service usage metrics from Azure Monitor API
   - Classify services: High (>75% capacity), Medium (25-75%), Low (<25%), None (0%)
   - Determine "recently active" (activity in last 7 days = active)
   - Create usage duration algorithm: "No activity for N days"
   - Endpoint: `GET /api/services/{id}/usage` → usage statistics

2. **Backend: Unused Service Flagging**
   - Service is "Unused" if: zero activity for 30+ days + still generating cost
   - Service is "Low Activity" if: <1 use/day average in last 7 days
   - Add properties to Service model: `UsageLevel`, `LastActivityDate`, `IsUnused`
   - Return usage flags in main services list endpoint

3. **Frontend: Visual Highlighting**
   - Unused services get prominent badge/icon
   - Separate section on dashboard: "Services needing attention"
   - Color scheme: unused = yellow/orange warning color
   - Add filter toggle: "Show unused services only"
   - Sort to put unused services first or in dedicated section

4. **Frontend: Unused Service Details**
   - When user clicks unused service:
     - Show clear message: "This service exists in your account but isn't being used. Cloud vendors charge for keeping it available—even if you're not using it."
     - Show last activity date
     - Show days since last activity
     - No action buttons (read-only reminder)

5. **Testing**
   - Unit tests: classification logic (high/medium/low/none)
   - Integration tests: Azure Monitor integration
   - Manual testing: test subscriptions with known unused services

**Dependencies**: depends on Phase 2 (need service data first)  
**Parallel with**: None (logic is interdependent)  
**Deliverable**: Dashboard highlights unused services; user understands the "unused but billed" concept

---

### Phase 4: Service Explanations & Context (Story 3)

**Goal**: Help beginners understand what each service does

1. **Backend: Service Description Database**
   - Create static/config file with service explanations:
     - Service name: "App Service"
     - Simple explanation: "A place to run web applications (like websites)"
     - What it's used for: "Hosting web apps, APIs, or background jobs"
     - Beginner-friendly (no jargon)
   - Store as JSON file or database seeded data
   - Endpoint: `GET /api/services/{id}/description`
   - Include in main service list response

2. **Frontend: Info Icon & Tooltip**
   - Add info icon (i) next to each service name on list
   - On hover/click: show tooltip with explanation
   - For mobile: click to reveal (no hover)
   - Keep explanations visible on detail panel
   - Ensure text is scannable, under 2 sentences

3. **Frontend: Service Category Display**
   - Group visually by category (Compute, Database, Networking, etc.)
   - Category labels help users understand relationships
   - Color scheme per category for visual consistency

4. **Content Quality**
   - All explanations written for beginner audience
   - No acronyms without explanation
   - Real-world analogies when helpful
   - Consistent tone and format

5. **Testing**
   - Unit tests: description retrieval
   - Manual testing: read explanations for clarity and appropriateness
   - User testing with Azure beginners (target 90% understanding)

**Dependencies**: Depends on Phase 2 (need service list)  
**Parallel with**: Phase 3 (independent functionality)  
**Deliverable**: Users can click service info icons and see beginner-friendly explanations

---

### Phase 5: Service Deprecation & Version Awareness (Story 4)

**Goal**: Alert users to retiring services and available upgrades (awareness only)

1. **Backend: Service Lifecycle Data**
   - Source data from:
     - Azure official retirement announcements (API or feed)
     - Azure updates/announcements (parse or API)
     - Azure service health (public endpoint)
   - Create models: `DeprecationStatus`, `RetirementDate`, `AlternativeVersions`
   - Build mapping of service ID → deprecation info
   - Endpoint: `GET /api/services/{id}/lifecycle`

2. **Backend: Deprecation Detection**
   - Identify services retiring within 6–12 months
   - Identify services already deprecated
   - Identify if newer versions exist
   - NO automatic recommendations; just flag existence
   - Include retirement date and simple explanation

3. **Frontend: Deprecation Display**
   - Services with deprecation get warning badge/icon
   - In service list: subtle yellow/orange flag
   - In detail view: clear message like:
     - "This service is retiring by 2027-Q3. Azure will stop supporting it. You'll need to switch to something else by that date."
   - For version info: informational note "A newer version of this service exists. Consider learning about it if you want latest features."
   - Non-alarming tone and design

4. **Frontend: Alert Severity & Placement**
   - High severity (retiring soon, <6 months): prominent yellow/orange
   - Medium severity (6–12 months): subtle badge
   - Informational (newer version): blue info icon
   - Never appear as critical/error-level alerts

5. **Testing**
   - Unit tests: retirement date parsing and classification
   - Integration tests: Azure updates feed integration
   - Manual testing: deprecation messages are clear and non-alarming

**Dependencies**: Depends on Phase 2 (need service data first)  
**Parallel with**: Phase 4 (independent feature)  
**Deliverable**: Dashboard shows deprecation warnings and version info in calm, informational language

---

### Phase 6: Cost Trends & Visualization (Story 5)

**Goal**: Show cost history to help users spot spending patterns

1. **Backend: Historical Cost Data**
   - Fetch costs for past 3 months from Azure Cost Management API
   - Structure: `[{month: "2026-01", totalCost: 150.50}, ...]`
   - Cache historical data (daily refresh acceptable)
   - Endpoint: `GET /api/cost-history?months=3`
   - Also support: costs by service category per month

2. **Backend: Trend Calculation**
   - Calculate month-over-month change (increase/decrease/stable)
   - Identify spending trends (increasing, decreasing, flat)
   - No forecasting; just historical data (learning tool)

3. **Frontend: Chart Component**
   - Create Cost Trends component
   - Display line chart or bar chart (3 months of data)
   - X-axis: months; Y-axis: cost in USD
   - Color coding: green (decrease), red (increase), gray (stable)
   - Interactive: hover to see exact values
   - Responsive sizing

4. **Frontend: Trend Summary Text**
   - Below chart: simple statement
     - "Your spending increased by 15% from Jan to Feb" (if trending up)
     - "Your spending is stable" (if flat)
     - "Your spending decreased by 8% from Feb to Mar" (if trending down)

5. **Testing**
   - Unit tests: trend calculation logic
   - Integration tests: cost history API
   - E2E tests: chart rendering with sample data
   - Manual testing: accuracy of displayed trends

**Dependencies**: Depends on Phase 2 (need cost data)  
**Parallel with**: Phase 4 & 5 (independent feature)  
**Deliverable**: Dashboard shows 3-month cost trend as chart + trend description

---

## Verification & Testing Strategy

### Unit Tests
- Phase 1: DI container configuration, Azure client initialization
- Phase 2: Cost sorting, aggregation, formatting logic
- Phase 3: Usage classification (high/medium/low/none), last-activity logic
- Phase 4: Description retrieval, basic content validation
- Phase 5: Retirement date parsing, version mapping
- Phase 6: Trend calculation, monthly aggregation

### Integration Tests
- Azure API client connectivity (use test subscription)
- Cost data retrieval accuracy (compare against Azure portal)
- Usage metrics retrieval and classification
- Lifecycle data parsing and accuracy
- Data caching and refresh logic

### E2E Tests
- User flow: login → view dashboard → click unused service → see explanation → check trend chart
- Edge cases: empty subscription, no cost data, long service names, 100+ services
- Error states: Azure API down, missing credentials, slow API responses
- Cross-browser testing: Chrome, Edge, Firefox
- Responsive testing: desktop (1024px+) and tablet (768–1024px)

### User Acceptance Testing
- **Clarity Target**: 90% of beginner users understand what they see without external docs
- **Unused Detection Target**: 100% of services with <minimal usage are clearly marked
- **Deprecation Clarity**: 85% of users understand deprecation warnings without alarm
- **Performance Target**: All services list loads within 5 seconds (100+ services)

### Manual Testing Checklist
- [ ] Test with Azure test subscription (multiple services)
- [ ] Test with subscription having no services
- [ ] Test with subscription having unused services
- [ ] Test with missing cost data
- [ ] Test UI on desktop (1920x1080), tablet (768px), and narrower
- [ ] Test with long service names
- [ ] Test browser back/forward navigation
- [ ] Test page refresh at various states
- [ ] Test with different Azure regions
- [ ] Verify all explanations are beginner-friendly
- [ ] Verify deprecation warnings don't alarm users
- [ ] Verify trend calculations are accurate

---

## Scope Boundaries

### Included (v1 MVP)
- ✅ Single Azure subscription
- ✅ Read-only access only
- ✅ All 5 user stories (P1 + P2)
- ✅ Daily data refresh
- ✅ 3-month cost history
- ✅ Service-level costs (not per-resource)
- ✅ Desktop/tablet support (1024px+)
- ✅ English language only
- ✅ Local development deployment

### Explicitly Out of Scope (v2+)
- ❌ Real-time cost updates
- ❌ Multi-subscription support
- ❌ Mobile optimization (<768px)
- ❌ Advanced cost forecasting
- ❌ Automatic remediation/deletion recommendations
- ❌ Detailed per-resource cost breakdowns
- ❌ Localization/multi-language
- ❌ Nested cost allocation (by department/project)
- ❌ Production hosting/SLA guarantees
- ❌ Large-scale multi-tenant deployment

---

## Critical Architecture Decisions

| Decision | Rationale |
|----------|-----------|
| **No external database (v1)** | Keep it simple for demo/learning tool; cost history can be cached in memory |
| **Daily refresh, not real-time** | Cost data updates daily in Azure; good enough for learning tool |
| **Single subscription only** | Removes complexity; multi-sub is v2 feature |
| **Read-only enforced** | Safety is core value; no write operations ever |
| **Beginner-focused language** | All content must be understandable without Azure knowledge |
| **Calm, non-alarming design** | Deprecation/lifecycle info should educate, not panic |
| **Static service descriptions** | Maintain in code/config; no AI-generated or external content sourcing |

---

## Dependencies & Blockers

### External Dependencies
- ✅ Azure Cost Management API (public, available)
- ✅ Azure Resource Manager (public, available)
- ✅ Azure Service Health (public, available)
- ⚠️ Azure test subscription (needed for development)
- ⚠️ Azure Service Retirement announcements (manual curation possible)

### Development Blockers
- None identified. All resources are available.

### Risk Mitigations
- **Azure API throttling**: Implement exponential backoff; cache aggressively
- **Stale cost data**: Always show timestamp of last update; alert if data >1 day old
- **Missing lifecycle data**: Degrade gracefully; show all services even without retirement info
- **API credential exposure**: Use environment-based secrets; never commit credentials

---

## Files to Create

### Backend (.NET)
- `AzureCostDashboard.API/`
  - `Controllers/` — API endpoints
    - `ServicesController.cs` — GET /api/services, /api/services/{id}, /api/services/{id}/usage, etc.
    - `CostController.cs` — GET /api/cost-history
    - `HealthController.cs` — health check endpoint
  - `Services/`
    - `AzureCostService.cs` — Azure Cost Management client & cost retrieval
    - `AzureResourceService.cs` — Azure Resource Manager client & service enumeration
    - `UsageCalculationService.cs` — usage classification and unused detection
    - `ServiceDescriptionService.cs` — service explanations and metadata
    - `LifecycleDataService.cs` — deprecation and version info
  - `Models/`
    - `AzureService.cs`, `CostData.cs`, `ServiceLifecycle.cs`, `UsageMetrics.cs`, etc.
  - `Data/`
    - `service-descriptions.json` — beginner-friendly service explanations
    - `deprecation-data.json` — known retirement dates and version info
  - `Program.cs` — startup, DI configuration
  - `appsettings.json`, `appsettings.Development.json` — configuration

### Frontend (Angular)
- `src/app/`
  - `components/`
    - `dashboard/` — main dashboard layout
    - `service-list/` — service list display
    - `service-detail/` — service detail modal/panel
    - `cost-trends/` — cost history chart
    - `unused-services-alert/` — highlight unused section
  - `services/`
    - `api.service.ts` — HTTP client for backend
    - `service-data.service.ts` — service data management
    - `cost-calculator.service.ts` — client-side calculations
  - `models/`
    - `service.ts`, `cost-entry.ts`, `usage-metrics.ts`, etc.
  - `shared/` — shared components, utilities, styles
  - `app.module.ts` — app configuration, imports
  - `app.routing.ts` — routing configuration
- `angular.json` — Angular build config
- `tsconfig.json` — TypeScript config
- `package.json` — npm dependencies

### Configuration & Documentation
- `.github/workflows/` — CI/CD pipelines (optional for v1)
- `docs/`
  - `SETUP.md` — development environment setup
  - `ARCHITECTURE.md` — detailed architecture docs
  - `TESTING.md` — testing strategy and guide
  - `API.md` — backend API documentation
- `README.md` — project overview and quick start
- `docker-compose.yml` — optional for easy local run
- `.env.example` — example environment variables
- `.gitignore` — ignore Azure credentials, node_modules, build outputs

---

## Success Metrics

### Technical Metrics
- All 15 functional requirements implemented and tested
- Zero unhandled exceptions in normal use cases
- Handles 100+ services without UI lag or errors
- Cost data accuracy ±1 business day vs. Azure portal

### User Experience Metrics
- SC-001: Services display within 5 seconds
- SC-002: 90% of beginner users understand without external docs
- SC-003: Users identify unused services within 2 minutes
- SC-005: 85% user satisfaction ("easy to understand")
- SC-011: 85% understand deprecation warnings clearly
- SC-012: Deprecation info perceived as informational, not alarming

### Code Quality Metrics
- >70% test coverage (unit + integration)
- Zero security vulnerabilities in dependencies (via dependabot)
- Code follows C# and TypeScript style guides
- All modules documented (JSDoc/XML comments)

---

## Next Steps (Post-Planning)

1. **Refine Phase 1** — detailed design for project scaffolding
2. **Create development environment setup guide** — local dev prerequisites
3. **Define API contracts** — OpenAPI/Swagger spec for backend
4. **Design UI wireframes** — dashboard layout, service list, detail view
5. **Setup CI/CD** — automated testing and build workflows
6. **Environment setup** — Azure test subscription, local credentials
7. **Begin Phase 1 implementation** — project creation and infrastructure

---

**Plan Status**: ✅ READY FOR IMPLEMENTATION  
**Total Estimated Effort**: ~4–6 weeks (full-time) for all 5 stories end-to-end  
**MVP Effort (P1 only)**: ~2 weeks  
**Current Mode**: Planning complete; awaiting approval to proceed to Phase 1 implementation
