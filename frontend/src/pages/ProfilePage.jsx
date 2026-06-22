import { useEffect, useState } from 'react';
import { getMe, getCategories, getTeams, resolveCategory, forceSync, getMatches } from '../services/api';
import { useAuth } from '../auth/useAuth';

export default function ProfilePage() {
  const { user } = useAuth();
  
  // Data States
  const [profile, setProfile] = useState(null);
  const [categories, setCategories] = useState([]);
  const [teams, setTeams] = useState([]);
  const [history, setHistory] = useState([]);
  const [loading, setLoading] = useState(true);

  // Admin Form States
  const [adminSyncing, setAdminSyncing] = useState(false);
  const [adminResolving, setAdminResolving] = useState(false);
  const [selectedCategoryId, setSelectedCategoryId] = useState('');
  const [resolveAnswer, setResolveAnswer] = useState('');

  const loadData = async () => {
    try {
      const [profileRes, catRes, teamsRes, matchesRes] = await Promise.all([
        getMe(),
        getCategories(),
        getTeams(),
        getMatches({ status: 'finished' }) // Load past finished matches for prediction history
      ]);
      
      setProfile(profileRes.data);
      
      // Filter out already resolved categories for the admin dropdown
      setCategories(catRes.data.filter(c => !c.resolvedAt));
      setTeams(teamsRes.data);

      // Collect user votes on finished matches
      const finishedVotes = matchesRes.data.filter(m => m.userVote !== null);
      setHistory(finishedVotes);
    } catch (err) {
      console.error('Failed to load profile data:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, []);

  const handleForceSync = async () => {
    setAdminSyncing(true);
    try {
      const response = await forceSync();
      alert(response.data.message || 'Sync triggered successfully!');
      
      // Reload profile stats
      await loadData();
      
      // Trigger event to update navbar score
      window.dispatchEvent(new Event('score-updated'));
    } catch (err) {
      alert(err.response?.data?.message || 'Sync failed.');
    } finally {
      setAdminSyncing(false);
    }
  };

  const handleResolveCategory = async (e) => {
    e.preventDefault();
    if (!selectedCategoryId || !resolveAnswer.trim()) {
      alert('Please select a category and fill in the correct answer.');
      return;
    }

    setAdminResolving(true);
    try {
      const response = await resolveCategory(selectedCategoryId, resolveAnswer.trim());
      alert(response.data.message || 'Category resolved successfully!');
      
      // Clear admin form
      setSelectedCategoryId('');
      setResolveAnswer('');
      
      // Reload data
      await loadData();

      // Trigger event to update navbar score
      window.dispatchEvent(new Event('score-updated'));
    } catch (err) {
      alert(err.response?.data?.message || 'Resolution failed.');
    } finally {
      setAdminResolving(false);
    }
  };

  if (loading) {
    return (
      <div className="space-y-6 animate-pulse">
        <div className="glass rounded-3xl p-8 h-48 skeleton"></div>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
          <div className="glass rounded-3xl p-6 h-64 skeleton"></div>
          <div className="glass rounded-3xl p-6 h-64 skeleton"></div>
        </div>
      </div>
    );
  }

  // Calculate prediction accuracy percentage
  const totalPredictions = profile?.totalVotes || 0;
  const correctPredictions = (profile?.correctMatchPredictions || 0) + (profile?.correctCategoryPredictions || 0);
  const accuracy = totalPredictions > 0 ? Math.round((correctPredictions / totalPredictions) * 100) : 0;

  return (
    <div className="space-y-8 stagger-children">
      
      {/* 1. Header Profile Info */}
      <div className="glass rounded-3xl p-6 md:p-8 border border-white/5 shadow-2xl relative overflow-hidden flex flex-col md:flex-row items-center gap-6 text-center md:text-left">
        <div className="absolute top-0 right-0 w-64 h-64 bg-accent/5 rounded-full blur-3xl -z-10"></div>
        <img
          src={profile?.avatarUrl || `https://api.dicebear.com/7.x/initials/svg?seed=${profile?.displayName}`}
          alt=""
          className="w-20 h-20 rounded-full border-2 border-primary-light"
        />
        <div className="flex-1 space-y-1">
          <div className="flex flex-col md:flex-row md:items-center gap-2 justify-center md:justify-start">
            <h1 className="text-2xl font-black text-text">{profile?.displayName}</h1>
            {profile?.isAdmin && (
              <span className="px-3 py-1 bg-accent/20 text-accent border border-accent/20 rounded-full font-black text-[9px] tracking-widest uppercase max-w-fit mx-auto md:mx-0">
                Admin Privileges
              </span>
            )}
          </div>
          <p className="text-xs text-text-muted">{profile?.email}</p>
          <p className="text-xs text-text-muted font-semibold mt-2">Member since {new Date().getFullYear()}</p>
        </div>
      </div>

      {/* 2. Stats Grid */}
      <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-6">
        <div className="glass px-6 py-5 rounded-3xl border border-white/5 text-center shadow-lg">
          <div className="text-3xl font-black text-accent">{profile?.totalPoints}</div>
          <div className="text-[10px] uppercase font-extrabold tracking-widest text-text-muted mt-2">Total Points</div>
        </div>
        <div className="glass px-6 py-5 rounded-3xl border border-white/5 text-center shadow-lg">
          <div className="text-3xl font-black text-primary-light">{profile?.totalVotes}</div>
          <div className="text-[10px] uppercase font-extrabold tracking-widest text-text-muted mt-2">Predictions Placed</div>
        </div>
        <div className="glass px-6 py-5 rounded-3xl border border-white/5 text-center shadow-lg">
          <div className="text-3xl font-black text-success">{correctPredictions}</div>
          <div className="text-[10px] uppercase font-extrabold tracking-widest text-text-muted mt-2">Correct Predictions</div>
        </div>
        <div className="glass px-6 py-5 rounded-3xl border border-white/5 text-center shadow-lg">
          <div className="text-3xl font-black text-accent-light">{accuracy}%</div>
          <div className="text-[10px] uppercase font-extrabold tracking-widest text-text-muted mt-2">Accuracy Rate</div>
        </div>
      </div>

      {/* 3. Detailed Breakdown & Admin Panel */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        
        {/* Left Card: Prediction History */}
        <div className="glass rounded-3xl p-6 border border-white/5 shadow-2xl flex flex-col justify-between">
          <div>
            <h2 className="text-lg font-extrabold text-text-muted uppercase tracking-wide mb-6">
              ⚽ Prediction History
            </h2>

            {history.length > 0 ? (
              <div className="space-y-4 max-h-[360px] overflow-y-auto pr-1">
                {history.map((m) => {
                  const isCorrect = m.userVote.isCorrect;
                  const pts = m.userVote.pointsAwarded;

                  return (
                    <div key={m.id} className="glass-light p-4 rounded-2xl flex items-center justify-between border border-white/5">
                      <div className="text-left space-y-1">
                        <div className="font-bold text-xs">
                          {m.homeTeam.name} vs {m.awayTeam.name}
                        </div>
                        <span className="text-[9px] uppercase font-bold text-text-muted block">
                          Outcome: {m.homeScore}-{m.awayScore} ({m.result})
                        </span>
                        <span className="text-[10px] text-accent font-semibold block">
                          You Predicted: {m.userVote.predictedResult}
                        </span>
                      </div>

                      <div className="text-right">
                        <span className={`text-[10px] font-black uppercase tracking-wider px-2.5 py-1 rounded-full ${
                          isCorrect ? 'bg-success/20 text-success' : 'bg-danger/20 text-danger'
                        }`}>
                          {isCorrect ? 'Correct' : 'Incorrect'}
                        </span>
                        <span className="block text-[10px] font-bold text-text-muted mt-1.5">
                          +{pts} pts
                        </span>
                      </div>
                    </div>
                  );
                })}
              </div>
            ) : (
              <div className="text-center py-12 text-text-muted text-xs">
                No past predictions records yet. Completed matches will appear here.
              </div>
            )}
          </div>
        </div>

        {/* Right Card: Admin Actions (Only visible to admin) */}
        {profile?.isAdmin && (
          <div className="glass rounded-3xl p-6 border border-accent/20 shadow-2xl space-y-6">
            <h2 className="text-lg font-extrabold text-accent uppercase tracking-wide">
              🛠️ Admin Control Panel
            </h2>

            {/* Force Sync Action */}
            <div className="bg-surface/50 border border-white/5 p-4 rounded-2xl space-y-3 text-left">
              <h3 className="text-xs uppercase font-extrabold text-text tracking-wider">
                1. Sync External World Cup Data
              </h3>
              <p className="text-[11px] text-text-muted leading-relaxed">
                Immediately pull the latest team, match scheduler details, and active match results from the football-data.org API. Updates finished match scores and runs scoring calculations automatically.
              </p>
              <button
                disabled={adminSyncing}
                onClick={handleForceSync}
                className="w-full py-3 px-4 rounded-xl bg-primary hover:bg-primary-dark disabled:bg-primary-dark/50 text-white font-bold text-xs uppercase tracking-wider transition-all duration-300 shadow cursor-pointer"
              >
                {adminSyncing ? (
                  <span className="flex items-center justify-center gap-2">
                    <span className="w-3.5 h-3.5 border-2 border-white border-t-transparent rounded-full animate-spin"></span>
                    Syncing Data...
                  </span>
                ) : (
                  '⚡ Sync Teams & Matches Now'
                )}
              </button>
            </div>

            {/* Resolve Category Action */}
            <div className="bg-surface/50 border border-white/5 p-4 rounded-2xl space-y-4 text-left">
              <h3 className="text-xs uppercase font-extrabold text-text tracking-wider">
                2. Resolve Prediction Categories
              </h3>
              <p className="text-[11px] text-text-muted leading-relaxed">
                Manually input the final correct outcome for broad category predictions (e.g. World Cup Winner, Golden Boot, Golden Glove) to compute employee points.
              </p>

              <form onSubmit={handleResolveCategory} className="space-y-4">
                <div className="flex flex-col gap-1.5">
                  <label htmlFor="resolveCategory" className="text-[10px] uppercase font-bold text-text-muted">
                    Select Prediction Category
                  </label>
                  <select
                    id="resolveCategory"
                    value={selectedCategoryId}
                    onChange={(e) => {
                      setSelectedCategoryId(e.target.value);
                      setResolveAnswer(''); // Reset answer when category changes
                    }}
                    className="glass-light px-3 py-2.5 rounded-xl border border-white/5 text-xs font-semibold text-text focus:outline-none focus:border-primary transition-all duration-300"
                  >
                    <option value="" className="bg-surface">Choose category to resolve...</option>
                    {categories.map((c) => (
                      <option key={c.id} value={c.id} className="bg-surface text-text">
                        {c.name} ({c.answerType})
                      </option>
                    ))}
                  </select>
                </div>

                {selectedCategoryId && (
                  <div className="flex flex-col gap-1.5 animate-fade-in-up">
                    <label htmlFor="resolveAnswer" className="text-[10px] uppercase font-bold text-text-muted">
                      Input Correct Winner/Answer
                    </label>

                    {categories.find(c => c.id === parseInt(selectedCategoryId))?.answerType === 'Team' ? (
                      <select
                        id="resolveAnswer"
                        required
                        value={resolveAnswer}
                        onChange={(e) => setResolveAnswer(e.target.value)}
                        className="glass-light px-3 py-2.5 rounded-xl border border-white/5 text-xs font-semibold text-text focus:outline-none focus:border-primary transition-all duration-300"
                      >
                        <option value="" className="bg-surface">Select participating team...</option>
                        {teams.map((t) => (
                          <option key={t.id} value={t.name} className="bg-surface text-text">
                            {t.name} ({t.code})
                          </option>
                        ))}
                      </select>
                    ) : (
                      <input
                        id="resolveAnswer"
                        type="text"
                        required
                        value={resolveAnswer}
                        onChange={(e) => setResolveAnswer(e.target.value)}
                        placeholder="Type player name..."
                        className="glass-light px-3 py-2.5 rounded-xl border border-white/5 text-xs font-semibold text-text focus:outline-none focus:border-primary transition-all duration-300"
                      />
                    )}
                  </div>
                )}

                <button
                  type="submit"
                  disabled={adminResolving || !selectedCategoryId}
                  className="w-full py-3 px-4 rounded-xl bg-accent hover:bg-accent-light disabled:bg-accent/40 text-surface font-bold text-xs uppercase tracking-wider transition-all duration-300 shadow cursor-pointer"
                >
                  {adminResolving ? 'Computing Scores...' : '✓ Resolve and Distribute Points'}
                </button>
              </form>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
