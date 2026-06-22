import { createContext, useContext, useState, useEffect, useCallback, useMemo } from 'react';
import { PublicClientApplication, InteractionRequiredAuthError } from '@azure/msal-browser';
import { MsalProvider, useMsal, useIsAuthenticated } from '@azure/msal-react';
import { msalConfig, loginRequest, apiTokenRequest } from './authConfig';

const AzureAuthContext = createContext(null);

const msalInstance = new PublicClientApplication(msalConfig);

function AzureAuthInner({ children }) {
  const { instance, accounts } = useMsal();
  const isMsalAuthenticated = useIsAuthenticated();
  const [user, setUser] = useState(null);
  const [token, setToken] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const initAuth = async () => {
      try {
        const response = await instance.handleRedirectPromise();
        if (response) {
          setToken(response.accessToken);
          setUser({
            email: response.account.username,
            displayName: response.account.name || response.account.username,
          });
        } else if (accounts.length > 0) {
          try {
            const tokenResponse = await instance.acquireTokenSilent({
              ...apiTokenRequest,
              account: accounts[0],
            });
            setToken(tokenResponse.accessToken);
            setUser({
              email: accounts[0].username,
              displayName: accounts[0].name || accounts[0].username,
            });
          } catch (error) {
            if (error instanceof InteractionRequiredAuthError) {
              await instance.acquireTokenRedirect(apiTokenRequest);
            }
          }
        }
      } catch (err) {
        console.error('Azure auth error:', err);
      } finally {
        setLoading(false);
      }
    };
    initAuth();
  }, [instance, accounts]);

  const login = useCallback(async () => {
    await instance.loginRedirect(loginRequest);
  }, [instance]);

  const logout = useCallback(async () => {
    await instance.logoutRedirect({
      postLogoutRedirectUri: window.location.origin,
    });
  }, [instance]);

  const value = useMemo(() => ({
    user,
    token,
    login,
    logout,
    isAuthenticated: isMsalAuthenticated && !!token,
    loading,
  }), [user, token, login, logout, isMsalAuthenticated, loading]);

  return (
    <AzureAuthContext.Provider value={value}>
      {children}
    </AzureAuthContext.Provider>
  );
}

export function AzureAuthProvider({ children }) {
  return (
    <MsalProvider instance={msalInstance}>
      <AzureAuthInner>{children}</AzureAuthInner>
    </MsalProvider>
  );
}

export function useAzureAuth() {
  const context = useContext(AzureAuthContext);
  if (!context) {
    throw new Error('useAzureAuth must be used within an AzureAuthProvider');
  }
  return context;
}

export { AzureAuthContext };
