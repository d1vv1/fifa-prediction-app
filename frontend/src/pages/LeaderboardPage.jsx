import { useEffect, useState } from 'react';
import { getLeaderboard, getMe } from '../services/api';

export default function LeaderboardPage() {
  const [entries, setEntries] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [currentUser, setCurrentUser] = useState(null);
  
  // Pagination & Filtering
  const [filter, setFilter] = useState('all');
  const [page, setPage] = useState(1);
  const [pageSize] = useState(25);
  const [loading, setLoading] = useState(true);

  const fetchLeaderboard = async () => {
    setLoading(true);
    try {
      const [leaderboardRes, meRes] = await Promise.all([
        getLeaderboard({ filter, page, pageSize }),
        getMe()
      ]);
      setEntries(leaderboardRes.data.entries || []);
      setTotalCount(leaderboardRes.data.totalCount || 0);
      setCurrentUser(meRes.data);
    } catch (err) {
      console.error('Failed to load leaderboard:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchLeaderboard();
  }, [filter, page]);

  // Handle filter changes
  const handleFilterChange = (newFilter) => {
    setFilter(newFilter);
    setPage(1); // Reset to page 1 on filter change
  };

  const filters = [
    { label: '🏆 Overall', value: 'all', desc: 'Total points combined across all matches and tournament prediction categories.' },
    { label: '⚽ Match Predictor', value: 'matches', desc: 'Points earned from predicting match-by-match outcomes.' },
    { label: '🔮 Category Expert', value: 'categories', desc: 'Points earned from tournament category predictions (e.g. World Cup Winner).' },
    { label: '🛡️ Group Expert', value: 'group-expert', desc: 'Match outcome points combined with Group Winner category predictions.' },
  ];

  const totalPages = Math.ceil(totalCount / pageSize) || 1;

  return (
    <div className="space-y-6">
      {/* Header */}
      <div>
        <h1 className="text-3xl font-extrabold tracking-wide text-text bg-gradient-to-r from-accent to-accent-light bg-clip-text text-transparent">
          LEADERBOARD
        </h1>
        <p className="text-text-muted mt-1 text-sm">
          Track employee standings. Ties are broken by the earliest correct prediction placed.
        </p>
      </div>

      {/* Filter Selector Buttons */}
      <div className="glass rounded-3xl p-4 flex flex-col gap-4 border border-white/5 shadow-xl stagger-children">
        <div className="flex gap-1.5 flex-wrap">
          {filters.map((f) => (
            <button
              key={f.value}
              onClick={() => handleFilterChange(f.value)}
              className={`px-4 py-2.5 rounded-xl text-xs font-bold uppercase tracking-wider transition-all duration-300 cursor-pointer ${
                filter === f.value
                  ? 'bg-accent text-surface shadow'
                  : 'text-text-muted hover:text-text hover:bg-surface-lighter/40'
              }`}
            >
              {f.label}
            </button>
          ))}
        </div>
        <p className="text-xs text-text-muted italic border-t border-white/5 pt-3 pl-1">
          💡 {filters.find(f => f.value === filter).desc}
        </p>
      </div>

      {/* Leaderboard Table Card */}
      <div className="glass rounded-3xl border border-white/5 shadow-2xl overflow-hidden animate-fade-in-up">
        {loading ? (
          <div className="p-8 space-y-4 animate-pulse">
            <div className="h-10 skeleton rounded-xl"></div>
            {[...Array(5)].map((_, i) => (
              <div key={i} className="h-14 skeleton rounded-xl"></div>
            ))}
          </div>
        ) : entries.length > 0 ? (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="border-b border-white/5 text-[10px] uppercase font-black tracking-widest text-text-muted bg-surface/30">
                  <th className="py-4 px-6 text-center w-16">Rank</th>
                  <th className="py-4 px-4">User</th>
                  <th className="py-4 px-4 text-center">Correct Predictions</th>
                  <th className="py-4 px-4 text-center">Tie-Breaker (Earliest Correct)</th>
                  <th className="py-4 px-6 text-right w-24">Points</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-white/5">
                {entries.map((entry, index) => {
                  const isSelf = entry.employeeId === currentUser?.id;
                  const displayMedal = entry.rank === 1 ? '🥇' : entry.rank === 2 ? '🥈' : entry.rank === 3 ? '🥉' : null;
                  
                  // Formatting date
                  let formattedDate = '—';
                  if (entry.earliestCorrectVote) {
                    const d = new Date(entry.earliestCorrectVote);
                    formattedDate = d.toLocaleString(undefined, {
                      month: 'short',
                      day: 'numeric',
                      hour: '2-digit',
                      minute: '2-digit',
                    });
                  }

                  return (
                    <tr
                      key={entry.employeeId}
                      className={`transition-colors duration-200 ${
                        isSelf 
                          ? 'bg-primary/20 font-semibold border-y border-accent/20' 
                          : 'hover:bg-surface-light/35'
                      }`}
                    >
                      {/* Rank Column */}
                      <td className="py-4 px-6 text-center">
                        {displayMedal ? (
                          <span className="text-2xl">{displayMedal}</span>
                        ) : (
                          <span className={`text-xs font-bold ${isSelf ? 'text-accent' : 'text-text-muted'}`}>
                            #{entry.rank}
                          </span>
                        )}
                      </td>

                      {/* User Info Column */}
                      <td className="py-4 px-4">
                        <div className="flex items-center gap-3">
                          <img
                            src={entry.avatarUrl || `https://api.dicebear.com/7.x/initials/svg?seed=${entry.displayName}`}
                            alt=""
                            className="w-9 h-9 rounded-full border border-white/10 shadow-sm"
                          />
                          <div className="flex flex-col text-left">
                            <span className={`text-xs font-bold leading-none ${isSelf ? 'text-accent' : 'text-text'}`}>
                              {entry.displayName} {isSelf && '(You)'}
                            </span>
                            <span className="text-[10px] text-text-muted mt-1 font-medium">{entry.email}</span>
                          </div>
                        </div>
                      </td>

                      {/* Correct Predictions Count */}
                      <td className="py-4 px-4 text-center text-xs text-text font-bold">
                        {entry.correctPredictions}
                      </td>

                      {/* Tie-breaker Date */}
                      <td className="py-4 px-4 text-center text-xs text-text-muted font-medium">
                        {formattedDate}
                      </td>

                      {/* Total Points */}
                      <td className="py-4 px-6 text-right">
                        <span className={`text-sm font-black ${isSelf ? 'text-accent' : 'text-text'}`}>
                          {entry.totalPoints}
                        </span>
                        <span className="text-[9px] text-text-muted block font-semibold uppercase tracking-wider mt-0.5">
                          points
                        </span>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        ) : (
          <div className="p-12 text-center text-text-muted">
            <span className="text-4xl">📊</span>
            <p className="mt-3 font-semibold">No participants found in the leaderboard yet.</p>
          </div>
        )}

        {/* Pagination Footer */}
        {totalPages > 1 && (
          <div className="glass-light px-6 py-4 flex items-center justify-between border-t border-white/5">
            <button
              disabled={page <= 1}
              onClick={() => setPage(p => Math.max(p - 1, 1))}
              className="px-4 py-2 rounded-xl bg-surface-light border border-white/5 hover:border-primary disabled:opacity-40 text-xs font-bold tracking-wider uppercase transition-colors cursor-pointer"
            >
              ◀ Previous
            </button>
            <span className="text-xs text-text-muted font-semibold">
              Page {page} of {totalPages}
            </span>
            <button
              disabled={page >= totalPages}
              onClick={() => setPage(p => Math.min(p + 1, totalPages))}
              className="px-4 py-2 rounded-xl bg-surface-light border border-white/5 hover:border-primary disabled:opacity-40 text-xs font-bold tracking-wider uppercase transition-colors cursor-pointer"
            >
              Next ▶
            </button>
          </div>
        )}
      </div>
    </div>
  );
}
