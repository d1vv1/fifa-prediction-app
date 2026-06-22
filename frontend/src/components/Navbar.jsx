import { NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/useAuth';
import { useEffect, useState } from 'react';
import { getMe } from '../services/api';

export default function Navbar() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const [points, setPoints] = useState(0);

  useEffect(() => {
    let active = true;
    const fetchPoints = async () => {
      try {
        const response = await getMe();
        if (active && response.data) {
          setPoints(response.data.totalPoints);
        }
      } catch (err) {
        console.error('Failed to fetch user points in navbar:', err);
      }
    };

    fetchPoints();
    
    // Set up a listener for score updates if page changes or components trigger custom events
    const handleScoreUpdate = () => fetchPoints();
    window.addEventListener('score-updated', handleScoreUpdate);

    return () => {
      active = false;
      window.removeEventListener('score-updated', handleScoreUpdate);
    };
  }, []);

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  const navItems = [
    { label: 'Dashboard', path: '/' },
    { label: 'Matches', path: '/matches' },
    { label: 'Categories', path: '/categories' },
    { label: 'Leaderboard', path: '/leaderboard' },
    { label: 'Profile', path: '/profile' },
  ];

  return (
    <nav className="glass sticky top-0 z-50 px-4 md:px-8 py-3 flex items-center justify-between text-text shadow-lg">
      <div className="flex items-center gap-3 cursor-pointer" onClick={() => navigate('/')}>
        <span className="text-2xl md:text-3xl animate-float">🏆</span>
        <span className="font-bold text-lg md:text-xl tracking-wider bg-gradient-to-r from-accent to-accent-light bg-clip-text text-transparent">
          FIFA '26 PREDICTOR
        </span>
      </div>

      <div className="hidden md:flex items-center gap-1">
        {navItems.map((item) => (
          <NavLink
            key={item.path}
            to={item.path}
            className={({ isActive }) =>
              `px-4 py-2 rounded-xl text-sm font-medium transition-all duration-300 ${
                isActive
                  ? 'bg-primary/20 text-accent border border-primary/30 shadow-md'
                  : 'text-text-muted hover:text-text hover:bg-surface-lighter/50'
              }`
            }
          >
            {item.label}
          </NavLink>
        ))}
      </div>

      <div className="flex items-center gap-4">
        {/* Points display */}
        <div className="glass-light flex items-center gap-2 px-3 py-1.5 rounded-full border border-accent/20">
          <span className="text-accent text-sm">⚽</span>
          <span className="font-bold text-sm tracking-wide text-text">{points} pts</span>
        </div>

        {/* User Info / Avatar */}
        <div className="flex items-center gap-3">
          <img
            src={user?.avatarUrl || `https://api.dicebear.com/7.x/initials/svg?seed=${user?.displayName || 'User'}`}
            alt="Avatar"
            className="w-8 h-8 rounded-full border border-primary-light"
          />
          <div className="hidden lg:flex flex-col text-left">
            <span className="text-xs font-semibold text-text line-clamp-1 max-w-[120px]">
              {user?.displayName}
            </span>
            {user?.isAdmin && (
              <span className="text-[10px] uppercase font-bold text-accent tracking-wider">
                Admin
              </span>
            )}
          </div>
        </div>

        {/* Logout button */}
        <button
          onClick={handleLogout}
          className="text-xs px-3 py-1.5 rounded-xl border border-danger/30 text-danger hover:bg-danger/10 font-semibold transition-colors duration-300"
        >
          Sign Out
        </button>
      </div>
    </nav>
  );
}
