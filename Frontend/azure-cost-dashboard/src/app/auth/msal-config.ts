export const msalConfig = {
  auth: {
    clientId: '', // Set via environment
    authority: '',
    redirectUri: 'http://localhost:4200'
  },
  cache: {
    cacheLocation: 'localStorage' as const
  }
};

export const azureManagementScope = 'https://management.azure.com/user_impersonation';
