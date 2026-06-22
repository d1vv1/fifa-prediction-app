import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { getMe, getMatches, placeMatchVote, getLeaderboard } from '../services/api';
import CountdownTimer from '../components/CountdownTimer';

export default function DashboardPage() {
  const navigate = useNavigate();
  const [profile, setProfile] = useState(null);
  const [nextMatch, setNextMatch] = useState(null);
  const [recentMatches, setRecentMatches] = useState([]);
  const [topUsers, setTopUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [votingForId, setVotingForId] = useState(null);

  const fetchData = async () => {
    try {
      // Fetch user profile stats
      const profileRes = await getMe();
      setProfile(profileRes.data);

      // Fetch matches
      const matchesRes = await getMatches();
      const allMatches = matchesRes.data;

      // Filter next upcoming match
      const upcoming = allMatches.filter(m => m.status !== 'FINISHED' && !m.isLocked);
      if (upcoming.length > 0) {
        setNextMatch(upcoming[0]);
      }

      // Filter recent finished matches (max 3)
      const finished = allMatches.filter(m => m.status === 'FINISHED');
      setRecentMatches(finished.slice(0, 3));

      // Fetch top 3 leaderboard users
      const leaderboardRes = await getLeaderboard({ pageSize: 3 });
      setTopUsers(leaderboardRes.data.entries || []);
    } catch (err) {
      console.error('Failed to fetch dashboard data:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchData();
  }, []);

  const handleVote = async (matchId, result) => {
    setVotingForId(matchId);
    try {
      await placeMatchVote(matchId, result);
      
      // Trigger event to update score in Navbar
      window.dispatchEvent(new Event('score-updated'));
      
      // Refresh local dashboard data
      await fetchData();
    } catch (err) {
      alert(err.response?.data?.message || 'Failed to place vote.');
    } finally {
      setVotingForId(null);
    }
  };

  if (loading) {
    return (
      <div className="space-y-8 animate-pulse">
        {/* Profile Stats Header skeleton */}
        <div className="glass rounded-3xl p-6 md:p-8 flex flex-col md:flex-row gap-6 items-center justify-between">
          <div className="flex items-center gap-4">
            <div className="w-16 h-16 rounded-full skeleton"></div>
            <div className="space-y-2">
              <div className="w-48 h-6 rounded-lg skeleton"></div>
              <div className="w-32 h-4 rounded-lg skeleton"></div>
            </div>
          </div>
          <div className="flex gap-4">
            <div className="w-24 h-16 rounded-xl skeleton"></div>
            <div className="w-24 h-16 rounded-xl skeleton"></div>
          </div>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <div className="lg:col-span-2 space-y-6">
            <div className="glass rounded-3xl p-6 h-64 skeleton"></div>
            <div className="glass rounded-3xl p-6 h-48 skeleton"></div>
          </div>
          <div className="glass rounded-3xl p-6 h-96 skeleton"></div>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-8 stagger-children">
      {/* 1. Welcome & Stats Banner */}
      <div className="glass rounded-3xl p-6 md:p-8 flex flex-col md:flex-row gap-6 items-center justify-between border border-white/5 shadow-2xl relative overflow-hidden">
        <div className="absolute top-0 right-0 w-64 h-64 bg-primary/10 rounded-full blur-3xl -z-10"></div>
        
        <div className="flex items-center gap-4 text-center md:text-left flex-col md:flex-row">
          <img
            src={profile?.avatarUrl || `https://api.dicebear.com/7.x/initials/svg?seed=${profile?.displayName || 'User'}`}
            alt="Avatar"
            className="w-16 h-16 md:w-20 md:h-20 rounded-full border-2 border-accent"
          />
          <div>
            <h1 className="text-2xl md:text-3xl font-extrabold text-text">
              Welcome back, <span className="bg-gradient-to-r from-accent to-accent-light bg-clip-text text-transparent">{profile?.displayName}</span>!
            </h1>
            <p className="text-text-muted mt-1 text-sm">
              Ready to submit your predictions? Every correct prediction gets you closer to the grand prize!
            </p>
          </div>
        </div>

        {/* Mini stats cards */}
        <div className="flex gap-4 md:gap-6 flex-wrap justify-center">
          <div className="glass-light px-5 py-3 rounded-2xl border border-white/5 text-center min-w-[90px]">
            <div className="text-2xl font-black text-accent">{profile?.totalPoints}</div>
            <div className="text-[10px] uppercase font-bold tracking-wider text-text-muted mt-1">Total Points</div>
          </div>
          <div className="glass-light px-5 py-3 rounded-2xl border border-white/5 text-center min-w-[90px]">
            <div className="text-2xl font-black text-primary-light">
              #{profile?.totalPoints > 0 ? topUsers.findIndex(u => u.employeeId === profile?.id) + 1 || '—' : '—'}
            </div>
            <div className="text-[10px] uppercase font-bold tracking-wider text-text-muted mt-1">Rank</div>
          </div>
          <div className="glass-light px-5 py-3 rounded-2xl border border-white/5 text-center min-w-[90px]">
            <div className="text-2xl font-black text-success">{profile?.correctMatchPredictions + profile?.correctCategoryPredictions}</div>
            <div className="text-[10px] uppercase font-bold tracking-wider text-text-muted mt-1">Correct</div>
          </div>
        </div>
      </div>

      {/* 2. Main Grid */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        
        {/* Left Column: Predictions & Active Matches */}
        <div className="lg:col-span-2 space-y-6">
          
          {/* Next Match Card */}
          <div className="glass rounded-3xl p-6 border border-white/5 shadow-2xl relative overflow-hidden">
            <div className="flex justify-between items-center mb-6">
              <h2 className="text-lg font-extrabold tracking-wide text-text-muted uppercase">
                🔥 Next Upcoming Match
              </h2>
              {nextMatch && (
                <CountdownTimer
                  targetDate={nextMatch.kickoffUtc}
                  onLock={() => setNextMatch(prev => prev ? { ...prev, isLocked: true } : null)}
                />
              )}
            </div>

            {nextMatch ? (
              <div className="space-y-6 text-center">
                {/* Match Details */}
                <div className="text-xs font-bold text-accent tracking-wider uppercase">
                  {nextMatch.stage} {nextMatch.group ? `• ${nextMatch.group}` : ''}
                </div>

                {/* Teams Display */}
                <div className="flex items-center justify-center gap-4 md:gap-8">
                  {/* Home Team */}
                  <div className="flex-1 flex flex-col items-center">
                    <img
                      src={nextMatch.homeTeam.flagUrl}
                      alt={nextMatch.homeTeam.name}
                      className="w-16 h-12 md:w-20 md:h-14 object-contain shadow-md rounded border border-white/10"
                    />
                    <span className="font-bold text-text mt-2 text-sm md:text-base line-clamp-1">
                      {nextMatch.homeTeam.name}
                    </span>
                  </div>

                  {/* VS Divider */}
                  <span className="text-xl md:text-2xl font-extrabold text-text-muted italic px-2">VS</span>

                  {/* Away Team */}
                  <div className="flex-1 flex flex-col items-center">
                    <img
                      src={nextMatch.awayTeam.flagUrl}
                      alt={nextMatch.awayTeam.name}
                      className="w-16 h-12 md:w-20 md:h-14 object-contain shadow-md rounded border border-white/10"
                    />
                    <span className="font-bold text-text mt-2 text-sm md:text-base line-clamp-1">
                      {nextMatch.awayTeam.name}
                    </span>
                  </div>
                </div>

                {/* Vote Form */}
                <div className="bg-surface/50 border border-white/5 p-5 rounded-2xl space-y-3">
                  <p className="text-xs text-text-muted font-semibold uppercase tracking-wider">
                    Place Your Prediction (Match Winner = 3 Points)
                  </p>

                  <div className="grid grid-cols-3 gap-3">
                    {['Home', 'Draw', 'Away'].map((option) => {
                      const isVoted = nextMatch.userVote?.predictedResult === option;
                      const displayName = option === 'Home' 
                        ? nextMatch.homeTeam.code 
                        : option === 'Away' 
                          ? nextMatch.awayTeam.code 
                          : 'DRAW';

                      return (
                        <button
                          key={option}
                          disabled={votingForId !== null}
                          onClick={() => handleVote(nextMatch.id, option)}
                          className={`py-3 rounded-xl font-bold text-xs tracking-wider transition-all duration-300 cursor-pointer ${
                            isVoted
                              ? 'bg-accent text-surface border border-accent hover:bg-accent-light'
                              : 'bg-surface-light border border-white/10 hover:border-primary text-text hover:bg-surface-lighter'
                          }`}
                        >
                          {displayName}
                        </button>
                      );
                    })}
                  </div>

                  {nextMatch.userVote && (
                    <div className="text-xs text-accent font-semibold flex items-center justify-center gap-1 animate-checkmark">
                      <span>✓ Your prediction is locked in:</span>
                      <span className="underline">
                        {nextMatch.userVote.predictedResult === 'Home' 
                          ? nextMatch.homeTeam.name 
                          : nextMatch.userVote.predictedResult === 'Away' 
                            ? nextMatch.awayTeam.name 
                            : 'Draw'}
                      </span>
                    </div>
                  )}
                </div>
              </div>
            ) : (
              <div className="text-center py-10 text-text-muted">
                <span className="text-3xl">🎉</span>
                <p className="mt-2 text-sm">No upcoming matches available. Stay tuned!</p>
              </div>
            )}
          </div>

          {/* Recent Results Card */}
          <div className="glass rounded-3xl p-6 border border-white/5 shadow-2xl">
            <div className="flex justify-between items-center mb-6">
              <h2 className="text-lg font-extrabold tracking-wide text-text-muted uppercase">
                ⚽ Recent Match Results
              </h2>
              <Link to="/matches" className="text-xs text-primary-light hover:text-accent font-bold transition-colors">
                View All Matches →
              </Link>
            </div>

            {recentMatches.length > 0 ? (
              <div className="space-y-4">
                {recentMatches.map((m) => {
                  const points = m.userVote?.pointsAwarded || 0;
                  const isCorrect = m.userVote?.isCorrect;

                  return (
                    <div key={m.id} className="glass-light p-4 rounded-2xl flex items-center justify-between border border-white/5">
                      <div className="flex items-center gap-3 w-1/3">
                        <img src={m.homeTeam.flagUrl} alt="" className="w-8 h-6 object-contain rounded border border-white/10" />
                        <span className="font-bold text-xs line-clamp-1">{m.homeTeam.name}</span>
                      </div>
                      
                      <div className="flex flex-col items-center justify-center w-1/3">
                        <div className="font-black text-sm text-text bg-surface px-3 py-1 rounded-lg border border-white/5">
                          {m.homeScore} - {m.awayScore}
                        </div>
                        <span className="text-[10px] text-text-muted mt-1 uppercase font-bold tracking-wider">{m.stage}</span>
                      </div>

                      <div className="flex items-center justify-end gap-3 w-1/3 text-right">
                        <span className="font-bold text-xs line-clamp-1">{m.awayTeam.name}</span>
                        <img src={m.awayTeam.flagUrl} alt="" className="w-8 h-6 object-contain rounded border border-white/10" />
                      </div>

                      {/* Vote outcome badge */}
                      {m.userVote && (
                        <div className="ml-4 pl-4 border-l border-white/10 flex flex-col items-center">
                          <span className={`text-[10px] font-black uppercase tracking-wider px-2 py-0.5 rounded-full ${
                            isCorrect ? 'bg-success/20 text-success' : 'bg-danger/20 text-danger'
                          }`}>
                            {isCorrect ? 'Correct' : 'Incorrect'}
                          </span>
                          <span className="text-[10px] font-bold text-text-muted mt-0.5">+{points} pts</span>
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>
            ) : (
              <div className="text-center py-6 text-text-muted text-sm">
                No recent matches have finished yet.
              </div>
            )}
          </div>
        </div>

        {/* Right Column: Leaderboard Sidebar */}
        <div className="glass rounded-3xl p-6 border border-white/5 shadow-2xl flex flex-col justify-between">
          <div>
            <div className="flex justify-between items-center mb-6">
              <h2 className="text-lg font-extrabold tracking-wide text-text-muted uppercase">
                🏆 Top Standings
              </h2>
              <Link to="/leaderboard" className="text-xs text-primary-light hover:text-accent font-bold transition-colors">
                Leaderboard →
              </Link>
            </div>

            <div className="space-y-4">
              {topUsers.map((user, index) => {
                const isCurrentUser = user.employeeId === profile?.id;
                
                // Medal styles
                const medals = ['🥇', '🥈', '🥉'];
                const rankDisplay = index < 3 ? medals[index] : `#${user.rank}`;

                return (
                  <div
                    key={user.employeeId}
                    className={`p-3.5 rounded-2xl flex items-center justify-between border ${
                      isCurrentUser
                        ? 'bg-primary/20 border-accent/40 shadow-lg'
                        : 'glass-light border-white/5'
                    }`}
                  >
                    <div className="flex items-center gap-3">
                      <span className="text-lg w-6 text-center">{rankDisplay}</span>
                      <img
                        src={user.avatarUrl || `https://api.dicebear.com/7.x/initials/svg?seed=${user.displayName}`}
                        alt=""
                        className="w-8 h-8 rounded-full border border-white/10"
                      />
                      <div className="flex flex-col">
                        <span className={`text-xs font-bold ${isCurrentUser ? 'text-accent' : 'text-text'}`}>
                          {user.displayName} {isCurrentUser && '(You)'}
                        </span>
                        <span className="text-[10px] text-text-muted">{user.correctPredictions} correct</span>
                      </div>
                    </div>

                    <div className="text-right">
                      <span className="font-extrabold text-sm text-text">{user.totalPoints}</span>
                      <span className="text-[9px] block text-text-muted uppercase font-bold tracking-wider">Points</span>
                    </div>
                  </div>
                );
              })}
            </div>
          </div>

          <div className="mt-8 pt-6 border-t border-white/5 text-center">
            <button
              onClick={() => navigate('/matches')}
              className="w-full py-3.5 px-6 rounded-2xl bg-gradient-to-r from-primary to-primary-dark hover:from-primary-dark hover:to-primary text-white font-bold tracking-wider text-xs uppercase transition-all duration-300 shadow-lg hover:scale-[1.01] cursor-pointer"
            >
              ⚽ Go Predict Matches
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
