import { Outlet, NavLink } from 'react-router-dom';
import Navbar from './Navbar';

export default function Layout() {
  const mobileNavItems = [
    { label: 'Dash', icon: '🏠', path: '/' },
    { label: 'Matches', icon: '⚽', path: '/matches' },
    { label: 'Predict', icon: '🔮', path: '/categories' },
    { label: 'Rank', icon: '📊', path: '/leaderboard' },
    { label: 'Profile', icon: '👤', path: '/profile' },
  ];

  return (
    <div className="min-h-screen bg-animated-gradient text-text flex flex-col pb-16 md:pb-0">
      {/* Header Navigation */}
      <Navbar />

      {/* Main Page Content */}
      <main className="flex-1 w-full max-w-7xl mx-auto px-4 py-6 md:py-8 animate-fade-in-up">
        <Outlet />
      </main>

      {/* Mobile Bottom Navigation */}
      <div className="md:hidden fixed bottom-0 left-0 right-0 glass border-t border-white/5 py-1 px-4 flex items-center justify-around z-50">
        {mobileNavItems.map((item) => (
          <NavLink
            key={item.path}
            to={item.path}
            className={({ isActive }) =>
              `flex flex-col items-center gap-0.5 py-1 px-3 rounded-xl transition-all duration-300 ${
                isActive
                  ? 'text-accent scale-105 font-semibold bg-primary/10'
                  : 'text-text-muted hover:text-text'
              }`
            }
          >
            <span className="text-lg">{item.icon}</span>
            <span className="text-[10px] tracking-wide">{item.label}</span>
          </NavLink>
        ))}
      </div>
    </div>
  );
}
