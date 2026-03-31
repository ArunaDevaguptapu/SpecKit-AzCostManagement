# Tasks: Azure Cost Dashboard

**Input**: Design documents from `/specs/001-cost-dashboard/`
**Prerequisites**: `PLAN.md`, `spec.md`

**Implementation Profile**: `v1-demo`
For `v1-demo`, this task list follows the simplified execution approach in `PLAN.md` and overrides the detailed phase-based implementation flow.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Initialize a simple web app structure for demo delivery.

- [ ] T001 Create backend project skeleton in backend/AzureCostDashboard.Api/AzureCostDashboard.Api.csproj
- [ ] T002 Create frontend Angular project skeleton in frontend/package.json
- [ ] T003 [P] Add base backend configuration for local development in backend/AzureCostDashboard.Api/appsettings.Development.json
- [ ] T004 [P] Add base frontend environment configuration in frontend/src/environments/environment.ts
- [ ] T005 Create top-level project README with v1-demo run instructions in README.md

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Build minimal shared foundations required by all stories.

**⚠️ CRITICAL**: No user story implementation begins until this phase is complete.

- [X] T006 Define shared backend domain models for services, cost entries, and lifecycle alerts in backend/AzureCostDashboard.Api/Models/DashboardModels.cs
- [X] T007 [P] Implement minimal backend API bootstrap and routing in backend/AzureCostDashboard.Api/Program.cs
- [X] T008 [P] Implement one consolidated dashboard endpoint contract in backend/AzureCostDashboard.Api/Controllers/DashboardController.cs
- [X] T009 Build frontend API client service for dashboard payload retrieval in frontend/src/app/services/dashboard-api.service.ts
- [X] T010 Build single-page dashboard shell and route entry in frontend/src/app/pages/dashboard/dashboard.component.ts

**Checkpoint**: Foundation ready - user story work can proceed.

---

## Phase 3: User Story 1 - View Azure Services and Current Costs (Priority: P1) 🎯 MVP

**Goal**: Show active Azure services and monthly costs in clear, simple language.

**Independent Test**: Open the single dashboard page and verify service name, status, and monthly cost are visible and sorted by cost.

- [X] T011 [US1] Implement backend service list retrieval (real or mock fallback) in backend/AzureCostDashboard.Api/Services/ServiceCatalogService.cs
- [X] T012 [US1] Implement backend cost retrieval (real or mock fallback) in backend/AzureCostDashboard.Api/Services/CostDataService.cs
- [X] T013 [US1] Merge service and cost payload in dashboard endpoint response in backend/AzureCostDashboard.Api/Controllers/DashboardController.cs
- [X] T014 [P] [US1] Render service list table/cards in single-page dashboard UI in frontend/src/app/pages/dashboard/dashboard.component.html
- [X] T015 [P] [US1] Add cost-first sorting and simple status labels in frontend/src/app/pages/dashboard/dashboard.component.ts
- [X] T016 [US1] Add beginner-friendly cost explanation text block in frontend/src/app/pages/dashboard/dashboard.component.html

**Checkpoint**: User Story 1 is independently functional and demoable.

---

## Phase 4: User Story 2 - Identify Unused Services Still Generating Bills (Priority: P1)

**Goal**: Highlight likely unused but billable services using simplified logic.

**Independent Test**: Load dashboard data where some services have low/zero usage markers and confirm they are clearly highlighted as unused/low activity.

- [X] T017 [US2] Implement simplified unused-service rule engine (no Azure Monitor metrics) in backend/AzureCostDashboard.Api/Services/UnusedServiceEvaluator.cs
- [X] T018 [US2] Add unused/low-activity flags to dashboard response model in backend/AzureCostDashboard.Api/Models/DashboardModels.cs
- [X] T019 [US2] Populate unused-service explanation text in API payload in backend/AzureCostDashboard.Api/Controllers/DashboardController.cs
- [X] T020 [P] [US2] Add visual badges and highlight styling for unused services in frontend/src/app/pages/dashboard/dashboard.component.scss
- [ ] T021 [US2] Add "show unused only" toggle in single-page dashboard controls in frontend/src/app/pages/dashboard/dashboard.component.ts

**Checkpoint**: User Stories 1 and 2 both work independently.

---

## Phase 5: User Story 3 - Understand What Each Service Does (Priority: P2)

**Goal**: Provide simple beginner explanations for each service.

**Independent Test**: Click or expand a service on the dashboard and verify a plain-language description appears.

- [ ] T022 [US3] Create static beginner-friendly service description catalog in backend/AzureCostDashboard.Api/Data/service-descriptions.json
- [ ] T023 [US3] Add description lookup and mapping service in backend/AzureCostDashboard.Api/Services/ServiceDescriptionService.cs
- [ ] T024 [US3] Include per-service description in dashboard API payload in backend/AzureCostDashboard.Api/Controllers/DashboardController.cs
- [ ] T025 [US3] Add inline info/description display in single-page dashboard UI in frontend/src/app/pages/dashboard/dashboard.component.html

**Checkpoint**: User Stories 1-3 are independently functional.

---

## Phase 6: User Story 4 - Be Aware of Service Deprecation and Version Updates (Priority: P2)

**Goal**: Show lifecycle awareness using static/manual data in calm language.

**Independent Test**: Load services with lifecycle metadata and confirm deprecation/version notices display as informational, not alarming.

- [ ] T026 [US4] Create static lifecycle dataset for deprecation/version awareness in backend/AzureCostDashboard.Api/Data/lifecycle-alerts.json
- [ ] T027 [US4] Implement lifecycle lookup service with 6-12 month flagging rules in backend/AzureCostDashboard.Api/Services/LifecycleAlertService.cs
- [ ] T028 [US4] Add lifecycle fields and explanatory text to dashboard payload in backend/AzureCostDashboard.Api/Controllers/DashboardController.cs
- [ ] T029 [P] [US4] Add calm informational lifecycle badges/messages in frontend/src/app/pages/dashboard/dashboard.component.html
- [ ] T030 [US4] Apply non-alarming lifecycle visual styles in frontend/src/app/pages/dashboard/dashboard.component.scss

**Checkpoint**: User Stories 1-4 are independently functional.

---

## Phase 7: User Story 5 - View Cost Trends Over Time (Priority: P2)

**Goal**: Show a simple 3-month trend view using real or mocked cost history.

**Independent Test**: Open dashboard and verify a 3-month trend visualization and plain-language trend summary are visible.

- [ ] T031 [US5] Implement simplified 3-month cost history provider (real or mock) in backend/AzureCostDashboard.Api/Services/CostTrendService.cs
- [ ] T032 [US5] Add trend data contract to dashboard response model in backend/AzureCostDashboard.Api/Models/DashboardModels.cs
- [ ] T033 [US5] Return trend series and direction summary in dashboard endpoint in backend/AzureCostDashboard.Api/Controllers/DashboardController.cs
- [ ] T034 [P] [US5] Render simple trend chart section in single-page dashboard in frontend/src/app/pages/dashboard/dashboard.component.html
- [ ] T035 [US5] Add plain-language trend summary text rendering in frontend/src/app/pages/dashboard/dashboard.component.ts

**Checkpoint**: All user stories are independently functional for v1-demo.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Final demo readiness tasks aligned with v1-demo scope.

- [ ] T036 [P] Add explicit v1-demo limitations and mock-data notes in project documentation in docs/SETUP.md
- [ ] T037 Ensure graceful empty/error states for missing service or cost data in frontend/src/app/pages/dashboard/dashboard.component.html
- [ ] T038 Add a minimal backend API smoke test for dashboard endpoint in backend/AzureCostDashboard.Api.Tests/DashboardSmokeTests.cs
- [ ] T039 Add a minimal frontend render smoke test for dashboard shell in frontend/src/app/pages/dashboard/dashboard.component.spec.ts
- [ ] T040 Validate local run flow and update quickstart commands in README.md

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 (Setup)**: No dependencies
- **Phase 2 (Foundational)**: Depends on Phase 1 and blocks all user stories
- **Phases 3-7 (User Stories)**: Depend on Phase 2 completion
- **Phase 8 (Polish)**: Depends on all desired user stories

### User Story Dependencies

- **US1 (P1)**: Starts after Foundational
- **US2 (P1)**: Starts after Foundational and depends on US1 data fields
- **US3 (P2)**: Starts after Foundational and can run independently of US2
- **US4 (P2)**: Starts after Foundational and can run independently of US3
- **US5 (P2)**: Starts after Foundational and can run independently of US3/US4

### Suggested Completion Order

US1 -> US2 -> US3 -> US4 -> US5

---

## Parallel Execution Opportunities

- **Setup**: T003 and T004 can run in parallel
- **Foundational**: T007 and T008 can run in parallel
- **US1**: T014 and T015 can run in parallel
- **US2**: T020 can run in parallel with T017-T019 after API fields are defined
- **US4**: T029 can run in parallel with T030
- **US5**: T034 can run in parallel with T031-T033 once trend contract is stable
- **Polish**: T036, T038, and T039 can run in parallel

### Parallel Example: User Story 1

```bash
Task: "T014 [P] [US1] Render service list table/cards in single-page dashboard UI in frontend/src/app/pages/dashboard/dashboard.component.html"
Task: "T015 [P] [US1] Add cost-first sorting and simple status labels in frontend/src/app/pages/dashboard/dashboard.component.ts"
```

---

## Implementation Strategy

### v1-demo First

1. Complete Setup (Phase 1)
2. Complete Foundational (Phase 2)
3. Complete US1 and validate MVP behavior
4. Add US2 for unused-service awareness
5. Incrementally add US3-US5 using static/manual datasets where helpful
6. Complete minimal polish tasks for demo readiness

### Delivery Principle

Prioritize clarity and a working demonstration over completeness or production scale. Keep logic intentionally simple and favor deterministic demo behavior.
