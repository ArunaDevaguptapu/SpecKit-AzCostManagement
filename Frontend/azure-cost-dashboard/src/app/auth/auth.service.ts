import { Injectable, signal, computed } from '@angular/core';
import { PublicClientApplication, InteractionRequiredAuthError } from '@azure/msal-browser';
import { environment } from '../../environments/environment';
import { azureManagementScope } from './msal-config';

export interface AzureSubscription {
  subscriptionId: string;
  displayName: string;
  state: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private msalInstance: PublicClientApplication | null = null;
  private _initialized = false;

  readonly isLoggedIn = signal(false);
  readonly userName = signal<string | null>(null);
  readonly accessToken = signal<string | null>(null);
  readonly subscriptions = signal<AzureSubscription[]>([]);
  readonly selectedSubscription = signal<AzureSubscription | null>(null);
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);

  readonly hasSubscription = computed(() => this.selectedSubscription() !== null);

  async initialize(): Promise<void> {
    if (this._initialized) return;

    const clientId = environment.azure.clientId;
    const tenantId = environment.azure.tenantId;

    if (!clientId || clientId === 'YOUR_CLIENT_ID_HERE') {
      this.error.set('Azure AD Client ID not configured. See environment.ts.');
      return;
    }

    this.msalInstance = new PublicClientApplication({
      auth: {
        clientId,
        authority: `https://login.microsoftonline.com/${tenantId || 'common'}`,
        redirectUri: environment.azure.redirectUri
      },
      cache: { cacheLocation: 'localStorage' }
    });

    await this.msalInstance.initialize();
    await this.msalInstance.handleRedirectPromise();

    const accounts = this.msalInstance.getAllAccounts();
    if (accounts.length > 0) {
      this.isLoggedIn.set(true);
      this.userName.set(accounts[0].name ?? accounts[0].username);
      await this.acquireTokenSilently();
    }

    this._initialized = true;
  }

  async login(): Promise<void> {
    if (!this.msalInstance) {
      this.error.set('MSAL not initialized. Check Azure AD configuration.');
      return;
    }

    this.isLoading.set(true);
    this.error.set(null);

    try {
      const result = await this.msalInstance.loginPopup({
        scopes: [azureManagementScope]
      });

      if (result.account) {
        this.isLoggedIn.set(true);
        this.userName.set(result.account.name ?? result.account.username);
        this.accessToken.set(result.accessToken);
        await this.fetchSubscriptions();
      }
    } catch (err: any) {
      this.error.set(err.message || 'Login failed');
    } finally {
      this.isLoading.set(false);
    }
  }

  async logout(): Promise<void> {
    if (!this.msalInstance) return;
    await this.msalInstance.logoutPopup();
    this.isLoggedIn.set(false);
    this.userName.set(null);
    this.accessToken.set(null);
    this.subscriptions.set([]);
    this.selectedSubscription.set(null);
  }

  selectSubscription(sub: AzureSubscription): void {
    this.selectedSubscription.set(sub);
  }

  private async acquireTokenSilently(): Promise<void> {
    if (!this.msalInstance) return;
    const accounts = this.msalInstance.getAllAccounts();
    if (accounts.length === 0) return;

    try {
      const result = await this.msalInstance.acquireTokenSilent({
        scopes: [azureManagementScope],
        account: accounts[0]
      });
      this.accessToken.set(result.accessToken);
      await this.fetchSubscriptions();
    } catch (err) {
      if (err instanceof InteractionRequiredAuthError) {
        this.isLoggedIn.set(false);
      }
    }
  }

  async fetchSubscriptions(): Promise<void> {
    const token = this.accessToken();
    if (!token) return;

    try {
      const response = await fetch('https://management.azure.com/subscriptions?api-version=2022-12-01', {
        headers: { 'Authorization': `Bearer ${token}` }
      });

      if (!response.ok) {
        this.error.set(`Failed to fetch subscriptions: ${response.status}`);
        return;
      }

      const data = await response.json();
      const subs: AzureSubscription[] = (data.value || []).map((s: any) => ({
        subscriptionId: s.subscriptionId,
        displayName: s.displayName,
        state: s.state
      }));

      this.subscriptions.set(subs);

      // Auto-select if only one subscription
      if (subs.length === 1) {
        this.selectSubscription(subs[0]);
      }
    } catch (err: any) {
      this.error.set(err.message || 'Failed to fetch subscriptions');
    }
  }
}
