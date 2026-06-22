import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/useAuth';

export default function LoginPage() {
  const { isAuthenticated, login, loading } = useAuth();
  const navigate = useNavigate();

  const [email, setEmail] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const authMode = import.meta.env.VITE_AUTH_MODE || 'development';

  useEffect(() => {
    if (!loading && isAuthenticated) {
      navigate('/', { replace: true });
    }
  }, [isAuthenticated, loading, navigate]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (authMode !== 'development') return;

    if (!email) {
      setError('Work email is required');
      return;
    }

    setError('');
    setSubmitting(true);

    try {
      await login(email, displayName);
      navigate('/');
    } catch (err) {
      console.error(err);
      setError(err.response?.data?.message || 'Login failed. Make sure the backend is running.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleAzureLogin = async () => {
    setError('');
    try {
      await login();
    } catch (err) {
      console.error(err);
      setError('Microsoft Entra ID login failed.');
    }
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-animated-gradient flex items-center justify-center text-text">
        <div className="glass px-8 py-6 rounded-2xl flex flex-col items-center gap-4">
          <div className="w-12 h-12 border-4 border-primary border-t-transparent rounded-full animate-spin"></div>
          <p className="text-text-muted font-medium animate-pulse">Checking authentication...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-animated-gradient flex items-center justify-center p-4">
      <div className="glass w-full max-w-md rounded-3xl p-8 relative overflow-hidden shadow-2xl animate-fade-in-up border border-white/10">
        {/* Decorative circle glow */}
        <div className="absolute -top-24 -right-24 w-48 h-48 bg-primary/20 rounded-full blur-3xl"></div>
        <div className="absolute -bottom-24 -left-24 w-48 h-48 bg-accent/10 rounded-full blur-3xl"></div>

        {/* Content */}
        <div className="text-center mb-8 relative">
          <div className="text-5xl mb-4 animate-float">⚽🏆</div>
          <h1 className="text-3xl font-extrabold tracking-wider bg-gradient-to-r from-accent via-accent-light to-primary-light bg-clip-text text-transparent">
            FIFA WORLD CUP '26
          </h1>
          <p className="text-text-muted font-medium mt-2 text-sm tracking-wide uppercase">
            Office Predictor League
          </p>
        </div>

        {error && (
          <div className="mb-6 p-4 rounded-xl bg-danger/10 border border-danger/20 text-danger text-sm text-center font-medium animate-pulse">
            ⚠️ {error}
          </div>
        )}

        {authMode === 'azure' ? (
          <div className="flex flex-col gap-4">
            <p className="text-text-muted text-sm text-center mb-2">
              Welcome! Please log in with your corporate Microsoft account to make your tournament predictions.
            </p>
            <button
              onClick={handleAzureLogin}
              className="w-full py-4 px-6 rounded-2xl bg-white hover:bg-slate-100 text-slate-900 font-bold tracking-wide transition-all duration-300 flex items-center justify-center gap-3 shadow-lg hover:scale-[1.01] cursor-pointer"
            >
              {/* Microsoft Logo SVG */}
              <svg className="w-5 h-5" viewBox="0 0 23 23">
                <path fill="#f35325" d="M0 0h11v11H0z" />
                <path fill="#81bc06" d="M12 0h11v11H12z" />
                <path fill="#05a6f0" d="M0 12h11v11H0z" />
                <path fill="#ffba08" d="M12 12h11v11H12z" />
              </svg>
              Sign in with Microsoft
            </button>
          </div>
        ) : (
          <form onSubmit={handleSubmit} className="flex flex-col gap-5">
            <div className="bg-primary/10 border border-primary/20 rounded-xl px-4 py-2.5 mb-2 text-center text-xs text-primary-light font-medium">
              💻 DEVELOPMENT BYPASS MODE ENABLED
            </div>

            <div className="flex flex-col gap-2">
              <label htmlFor="email" className="text-xs uppercase font-bold tracking-wider text-text-muted">
                Work Email Address
              </label>
              <input
                id="email"
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="alex@company.com"
                className="w-full px-4 py-3 rounded-xl bg-surface border border-white/10 text-text placeholder:text-text-muted focus:outline-none focus:border-primary focus:ring-1 focus:ring-primary transition-all duration-300"
              />
            </div>

            <div className="flex flex-col gap-2">
              <label htmlFor="displayName" className="text-xs uppercase font-bold tracking-wider text-text-muted">
                Display Name (Optional)
              </label>
              <input
                id="displayName"
                type="text"
                value={displayName}
                onChange={(e) => setDisplayName(e.target.value)}
                placeholder="Alex Smith"
                className="w-full px-4 py-3 rounded-xl bg-surface border border-white/10 text-text placeholder:text-text-muted focus:outline-none focus:border-primary focus:ring-1 focus:ring-primary transition-all duration-300"
              />
            </div>

            <button
              type="submit"
              disabled={submitting}
              className="w-full mt-2 py-3.5 px-6 rounded-xl bg-primary hover:bg-primary-dark disabled:bg-primary-dark/50 text-white font-bold tracking-wide transition-all duration-300 hover:scale-[1.01] shadow-lg cursor-pointer"
            >
              {submitting ? 'Signing in...' : 'Sign In'}
            </button>
          </form>
        )}

        <div className="mt-8 text-center text-xs text-text-muted border-t border-white/5 pt-4">
          FIFA World Cup 2026 Office Prediction App. All rights reserved.
        </div>
      </div>
    </div>
  );
}
