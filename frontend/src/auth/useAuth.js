import { useContext } from 'react';
import { DevAuthContext } from './DevAuthProvider';
import { AzureAuthContext } from './AzureAuthProvider';

const AUTH_MODE = import.meta.env.VITE_AUTH_MODE || 'development';

export function useAuth() {
  const devAuth = useContext(DevAuthContext);
  const azureAuth = useContext(AzureAuthContext);

  if (AUTH_MODE === 'azure') {
    if (!azureAuth) {
      throw new Error('useAuth must be used within an AzureAuthProvider');
    }
    return azureAuth;
  }

  if (!devAuth) {
    throw new Error('useAuth must be used within a DevAuthProvider');
  }
  return devAuth;
}
