import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DashboardApiService } from '../../services/dashboard-api.service';
import { DashboardResponse, AzureService, SubscriptionInfo } from '../../models/dashboard.models';

interface CategoryGroup {
  category: string;
  services: AzureService[];
  totalCost: number;
  count: number;
}

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(DashboardApiService);

  dashboard = signal<DashboardResponse | null>(null);
  loading = signal(true);
  error = signal<string | null>(null);

  subscriptions = signal<SubscriptionInfo[]>([]);
  selectedSubscriptionId = signal<string | null>(null);

  // Sidebar selection
  selectedCategory = signal<string | null>(null);

  // Pagination
  pageSize = 10;
  currentPage = signal(1);

  selectedSubscriptionName = computed(() => {
    const id = this.selectedSubscriptionId();
    const sub = this.subscriptions().find(s => s.id === id);
    return sub?.name ?? id;
  });

  groupedServices = computed<CategoryGroup[]>(() => {
    const data = this.dashboard();
    if (!data) return [];
    const map = new Map<string, AzureService[]>();
    for (const svc of data.services) {
      const cat = svc.category || 'Other';
      if (!map.has(cat)) map.set(cat, []);
      map.get(cat)!.push(svc);
    }
    return Array.from(map.entries())
      .map(([category, services]) => ({
        category,
        services,
        totalCost: services.reduce((sum, s) => sum + s.monthlyCost, 0),
        count: services.length
      }))
      .sort((a, b) => b.totalCost - a.totalCost);
  });

  activeCategory = computed(() => {
    const sel = this.selectedCategory();
    const groups = this.groupedServices();
    if (!groups.length) return null;
    return groups.find(g => g.category === sel) ?? groups[0];
  });

  pagedServices = computed(() => {
    const cat = this.activeCategory();
    if (!cat) return [];
    const start = (this.currentPage() - 1) * this.pageSize;
    return cat.services.slice(start, start + this.pageSize);
  });

  totalPages = computed(() => {
    const cat = this.activeCategory();
    if (!cat) return 0;
    return Math.ceil(cat.services.length / this.pageSize);
  });

  pageStart = computed(() => {
    const cat = this.activeCategory();
    if (!cat || cat.count === 0) return 0;
    return (this.currentPage() - 1) * this.pageSize + 1;
  });

  pageEnd = computed(() => {
    const cat = this.activeCategory();
    if (!cat) return 0;
    return Math.min(this.currentPage() * this.pageSize, cat.count);
  });

  costExplainer = computed(() => {
    const data = this.dashboard();
    if (!data) return '';
    const total = data.totalMonthlyCost;
    const count = data.services.length;
    const cats = this.groupedServices().length;
    if (count === 0) return 'No resources found in this subscription.';
    const daily = total / 30;
    const topCat = this.groupedServices()[0];
    let tip = `You have ${count} resource${count === 1 ? '' : 's'} across ${cats} categor${cats === 1 ? 'y' : 'ies'}, ` +
      `costing roughly ${this.formatCost(daily, data.currency)} per day. `;
    if (topCat) {
      tip += `Your biggest spend is ${topCat.category} (${this.formatCost(topCat.totalCost, data.currency)}).`;
    }
    return tip;
  });

  ngOnInit(): void {
    this.api.getSubscriptions().subscribe({
      next: (subs) => {
        this.subscriptions.set(subs);
        if (subs.length > 0) {
          this.selectedSubscriptionId.set(subs[0].id);
        }
        this.loadDashboard();
      },
      error: () => this.loadDashboard()
    });
  }

  onSubscriptionChange(event: Event): void {
    const select = event.target as HTMLSelectElement;
    this.selectedSubscriptionId.set(select.value);
    this.loadDashboard();
  }

  selectCategory(category: string): void {
    this.selectedCategory.set(category);
    this.currentPage.set(1);
  }

  goToPage(page: number): void {
    if (page >= 1 && page <= this.totalPages()) {
      this.currentPage.set(page);
    }
  }

  loadDashboard(): void {
    this.loading.set(true);
    this.error.set(null);

    this.api.getDashboard(this.selectedSubscriptionId() ?? undefined).subscribe({
      next: (data) => {
        this.dashboard.set(data);
        this.loading.set(false);
        // Auto-select first category
        const groups = this.groupedServices();
        if (groups.length) {
          this.selectedCategory.set(groups[0].category);
        }
        this.currentPage.set(1);
      },
      error: (err) => {
        this.error.set('Unable to load dashboard data. Make sure the backend API is running.');
        this.loading.set(false);
        console.error('Dashboard API error:', err);
      }
    });
  }

  formatCost(cost: number, currency: string): string {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: currency
    }).format(cost);
  }

  getUsageBadgeClass(service: AzureService): string {
    if (service.isUnused) return 'badge-unused';
    switch (service.usageLevel) {
      case 'High': return 'badge-high';
      case 'Medium': return 'badge-medium';
      case 'Low': return 'badge-low';
      case 'None': return 'badge-none';
      default: return '';
    }
  }

  getCategoryIcon(category: string): string {
    const icons: Record<string, string> = {
      'Compute': '🖥️',
      'Databases': '🗄️',
      'Storage': '☁️',
      'Networking': '🌐',
      'Security': '🔒',
      'Monitoring': '📈',
      'Other': '📦'
    };
    return icons[category] ?? '📦';
  }
}
