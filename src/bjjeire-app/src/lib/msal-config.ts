import {
  PublicClientApplication,
  type Configuration,
} from '@azure/msal-browser'
import { env } from '@/config/env'

const authority = env.MSAL_TENANT_ID
  ? `https://login.microsoftonline.com/${env.MSAL_TENANT_ID}`
  : ''

const msalConfig: Configuration = {
  auth: {
    clientId: env.MSAL_CLIENT_ID,
    authority,
    redirectUri: globalThis.location.origin,
  },
  cache: { cacheLocation: 'memoryStorage' },
}

export const msalInstance = new PublicClientApplication(msalConfig)

export const loginRequest = {
  scopes: [env.MSAL_API_SCOPE],
}
