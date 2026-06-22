import { useEffect, useState } from 'react';
import { getMatches, placeMatchVote } from '../services/api';
import CountdownTimer from '../components/CountdownTimer';

export default function MatchesPage() {
  const [matches, setMatches] = useState([]);
  const [loading, setLoading] = useState(true);
  
  // Filters
  const [statusFilter, setStatusFilter] = useState('upcoming');
  const [stageFilter, setStageFilter] = useState('all');
  
  // Loading state for individual voting actions
  const [votingForId, setVotingForId] = useState(null);

  const fetchMatchesData = async () => {
    setLoading(true);
    try {
      const response = await getMatches({
        status: statusFilter === 'all' ? undefined : statusFilter,
        stage: stageFilter === 'all' ? undefined : stageFilter
      });
      setMatches(response.data);
    } catch (err) {
      console.error('Failed to load matches:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchMatchesData();
  }, [statusFilter, stageFilter]);

  const handleVoteSubmit = async (matchId, result) => {
    setVotingForId(matchId);
    try {
      await placeMatchVote(matchId, result);
      
      // Update Navbar score
      window.dispatchEvent(new Event('score-updated'));
      
      // Refresh match stats
      const response = await getMatches({
        status: statusFilter === 'all' ? undefined : statusFilter,
        stage: stageFilter === 'all' ? undefined : stageFilter
      });
      setMatches(response.data);
    } catch (err) {
      alert(err.response?.data?.message || 'Failed to place vote.');
    } finally {
      setVotingForId(null);
    }
  };

  const statusOptions = [
    { label: 'Upcoming', value: 'upcoming' },
    { label: 'Live / Active', value: 'live' },
    { label: 'Finished', value: 'finished' },
    { label: 'All Matches', value: 'all' },
  ];

  const stageOptions = [
    { label: 'All Stages', value: 'all' },
    { label: 'Group Stage', value: 'Group Stage' },
    { label: 'Round of 32', value: 'Round of 32' },
    { label: 'Round of 16', value: 'Round of 16' },
    { label: 'Quarter-Finals', value: 'Quarter-Finals' },
    { label: 'Semi-Finals', value: 'Semi-Finals' },
    { label: '3rd Place', value: '3rd Place' },
    { label: 'Final', value: 'Final' },
  ];

  return (
    <div className="space-y-6">
      {/* Page Title */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <h1 className="text-3xl font-extrabold tracking-wide text-text bg-gradient-to-r from-accent to-accent-light bg-clip-text text-transparent">
            WORLD CUP MATCHES
          </h1>
          <p className="text-text-muted mt-1 text-sm">
            Predict the outcome of every match before kickoff to claim points.
          </p>
        </div>
      </div>

      {/* Filter Tabs */}
      <div className="glass rounded-3xl p-4 flex flex-col md:flex-row gap-4 border border-white/5 shadow-xl">
        {/* Status Filter */}
        <div className="flex-1 flex gap-1 flex-wrap">
          {statusOptions.map((opt) => (
            <button
              key={opt.value}
              onClick={() => setStatusFilter(opt.value)}
              className={`px-4 py-2 rounded-xl text-xs font-bold uppercase tracking-wider transition-all duration-300 cursor-pointer ${
                statusFilter === opt.value
                  ? 'bg-accent text-surface shadow'
                  : 'text-text-muted hover:text-text hover:bg-surface-lighter/40'
              }`}
            >
              {opt.label}
            </button>
          ))}
        </div>

        {/* Stage Filter Selector */}
        <div className="flex items-center gap-2">
          <label className="text-xs uppercase font-bold text-text-muted tracking-wider">Stage:</label>
          <select
            value={stageFilter}
            onChange={(e) => setStageFilter(e.target.value)}
            className="glass-light text-xs font-semibold px-4 py-2.5 rounded-xl border border-white/5 text-text focus:outline-none focus:border-primary focus:ring-1 focus:ring-primary transition-all duration-300"
          >
            {stageOptions.map((opt) => (
              <option key={opt.value} value={opt.value} className="bg-surface text-text">
                {opt.label}
              </option>
            ))}
          </select>
        </div>
      </div>

      {/* Match Cards List */}
      {loading ? (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-6 animate-pulse">
          {[...Array(4)].map((_, i) => (
            <div key={i} className="glass rounded-3xl p-6 h-56 skeleton"></div>
          ))}
        </div>
      ) : matches.length > 0 ? (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-6 stagger-children">
          {matches.map((m) => {
            const hasVote = !!m.userVote;
            const points = m.userVote?.pointsAwarded || 0;
            const isCorrect = m.userVote?.isCorrect;

            return (
              <div
                key={m.id}
                className={`glass rounded-3xl p-6 flex flex-col justify-between border shadow-lg hover:shadow-2xl transition-all duration-300 ${
                  m.status === 'FINISHED'
                    ? isCorrect
                      ? 'border-success/30 bg-success/5'
                      : hasVote
                        ? 'border-danger/30 bg-danger/5'
                        : 'border-white/5'
                    : m.status === 'LIVE'
                      ? 'border-primary-light/40 pulse-primary bg-primary/5'
                      : hasVote
                        ? 'border-accent/30 bg-accent/5'
                        : 'border-white/5'
                }`}
              >
                {/* Card Header: Stage / Group & Lock Timer */}
                <div className="flex justify-between items-center mb-5">
                  <div className="flex flex-col text-left">
                    <span className="text-[10px] uppercase font-bold tracking-widest text-accent">
                      {m.stage}
                    </span>
                    {m.group && (
                      <span className="text-[10px] text-text-muted font-semibold mt-0.5">
                        {m.group}
                      </span>
                    )}
                  </div>
                  
                  {m.status !== 'FINISHED' ? (
                    <CountdownTimer
                      targetDate={m.kickoffUtc}
                      onLock={() => {
                        // Dynamically update match locked state
                        setMatches(prev =>
                          prev.map(match =>
                            match.id === m.id ? { ...match, isLocked: true } : match
                          )
                        );
                      }}
                    />
                  ) : (
                    <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold bg-surface-light border border-white/10 text-text-muted">
                      🏁 FINISHED
                    </span>
                  )}
                </div>

                {/* Card Body: Teams & Scores */}
                <div className="flex items-center justify-between gap-4 text-center my-2">
                  {/* Home Team */}
                  <div className="flex-1 flex flex-col items-center">
                    <img
                      src={m.homeTeam.flagUrl}
                      alt={m.homeTeam.name}
                      className="w-12 h-9 object-contain shadow-md rounded border border-white/10"
                    />
                    <span className="font-bold text-xs mt-2 text-text line-clamp-1 max-w-[120px]">
                      {m.homeTeam.name}
                    </span>
                  </div>

                  {/* Score or VS */}
                  <div className="flex flex-col items-center">
                    {m.status === 'FINISHED' || m.status === 'LIVE' ? (
                      <div className="font-black text-lg tracking-wide text-text bg-surface px-4 py-1.5 rounded-xl border border-white/5">
                        {m.homeScore} - {m.awayScore}
                      </div>
                    ) : (
                      <div className="font-bold text-xs italic text-text-muted bg-surface px-3 py-1 rounded-full border border-white/5">
                        VS
                      </div>
                    )}
                    {m.status === 'LIVE' && (
                      <span className="text-[9px] uppercase font-bold text-danger animate-pulse tracking-widest mt-1">
                        LIVE
                      </span>
                    )}
                  </div>

                  {/* Away Team */}
                  <div className="flex-1 flex flex-col items-center">
                    <img
                      src={m.awayTeam.flagUrl}
                      alt={m.awayTeam.name}
                      className="w-12 h-9 object-contain shadow-md rounded border border-white/10"
                    />
                    <span className="font-bold text-xs mt-2 text-text line-clamp-1 max-w-[120px]">
                      {m.awayTeam.name}
                    </span>
                  </div>
                </div>

                {/* Card Footer: Vote Form or Result Indicator */}
                <div className="mt-5 pt-4 border-t border-white/5">
                  {m.status === 'FINISHED' ? (
                    <div className="flex items-center justify-between">
                      <div className="flex flex-col text-left">
                        <span className="text-[10px] text-text-muted font-semibold uppercase tracking-wider">
                          Result
                        </span>
                        <span className="font-bold text-xs text-text mt-0.5">
                          {m.result === 'Home' 
                            ? `${m.homeTeam.name} Win` 
                            : m.result === 'Away' 
                              ? `${m.awayTeam.name} Win` 
                              : 'Draw'}
                        </span>
                      </div>

                      {hasVote ? (
                        <div className="text-right">
                          <span className={`text-xs font-black uppercase tracking-wider px-3 py-1 rounded-full ${
                            isCorrect ? 'bg-success/20 text-success' : 'bg-danger/20 text-danger'
                          }`}>
                            {isCorrect ? '✓ Correct' : '✗ Incorrect'}
                          </span>
                          <span className="block text-[10px] text-text-muted font-bold mt-1">
                            {points > 0 ? `+${points} points awarded` : '0 points awarded'}
                          </span>
                        </div>
                      ) : (
                        <span className="text-xs text-text-muted italic">No prediction submitted</span>
                      )}
                    </div>
                  ) : m.isLocked ? (
                    <div className="flex justify-between items-center">
                      <span className="text-xs text-text-muted italic">
                        Voting closed at match kickoff.
                      </span>
                      {hasVote ? (
                        <span className="text-xs font-bold text-accent">
                          Predicted: {m.userVote.predictedResult === 'Home' 
                            ? m.homeTeam.code 
                            : m.userVote.predictedResult === 'Away' 
                              ? m.awayTeam.code 
                              : 'DRAW'}
                        </span>
                      ) : (
                        <span className="text-xs text-danger font-semibold">Missed voting window</span>
                      )}
                    </div>
                  ) : (
                    <div className="space-y-3">
                      <div className="flex justify-between items-center">
                        <span className="text-[10px] uppercase font-bold tracking-wider text-text-muted">
                          Predict Winner (Win = 3pts)
                        </span>
                        {hasVote && (
                          <span className="text-[10px] text-accent font-semibold animate-checkmark">
                            ✓ Predicted: {m.userVote.predictedResult === 'Home' 
                              ? m.homeTeam.code 
                              : m.userVote.predictedResult === 'Away' 
                                ? m.awayTeam.code 
                                : 'DRAW'}
                          </span>
                        )}
                      </div>

                      <div className="grid grid-cols-3 gap-2">
                        {['Home', 'Draw', 'Away'].map((opt) => {
                          const isVoted = m.userVote?.predictedResult === opt;
                          const label = opt === 'Home' 
                            ? m.homeTeam.code 
                            : opt === 'Away' 
                              ? m.awayTeam.code 
                              : 'DRAW';

                          return (
                            <button
                              key={opt}
                              disabled={votingForId !== null}
                              onClick={() => handleVoteSubmit(m.id, opt)}
                              className={`py-2 px-1 rounded-xl text-[10px] font-bold tracking-wider transition-all duration-300 cursor-pointer ${
                                isVoted
                                  ? 'bg-accent text-surface border border-accent hover:bg-accent-light'
                                  : 'bg-surface border border-white/5 hover:border-primary text-text hover:bg-surface-light'
                              }`}
                            >
                              {label}
                            </button>
                          );
                        })}
                      </div>
                    </div>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      ) : (
        <div className="glass rounded-3xl p-12 border border-white/5 text-center text-text-muted shadow-lg">
          <span className="text-4xl">⚽</span>
          <p className="mt-3 font-semibold">No matches found matching these filters.</p>
        </div>
      )}
    </div>
  );
}
