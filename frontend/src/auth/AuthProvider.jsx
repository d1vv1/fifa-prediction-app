import { DevAuthProvider } from './DevAuthProvider';
import { AzureAuthProvider } from './AzureAuthProvider';

const AUTH_MODE = import.meta.env.VITE_AUTH_MODE || 'development';

export function AuthProvider({ children }) {
  if (AUTH_MODE === 'azure') {
    return <AzureAuthProvider>{children}</AzureAuthProvider>;
  }
  return <DevAuthProvider>{children}</DevAuthProvider>;
}
