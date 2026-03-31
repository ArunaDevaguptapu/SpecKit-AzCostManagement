import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { DashboardResponse, SubscriptionInfo } from '../models/dashboard.models';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class DashboardApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getSubscriptions(): Observable<SubscriptionInfo[]> {
    return this.http.get<SubscriptionInfo[]>(`${this.baseUrl}/dashboard/subscriptions`);
  }

  getDashboard(subscriptionId?: string): Observable<DashboardResponse> {
    let headers = new HttpHeaders();
    if (subscriptionId) {
      headers = headers.set('X-Azure-SubscriptionId', subscriptionId);
    }
    return this.http.get<DashboardResponse>(`${this.baseUrl}/dashboard`, { headers });
  }
}
