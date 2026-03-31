export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5260/api',
  azure: {
    clientId: 'YOUR_CLIENT_ID_HERE',       // From Azure AD App Registration
    tenantId: 'YOUR_TENANT_ID_HERE',       // From Azure AD (or 'common' for multi-tenant)
    redirectUri: 'http://localhost:4200'
  }
};
