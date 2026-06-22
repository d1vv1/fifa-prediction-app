import { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { getMatch, placeMatchVote } from '../services/api';
import CountdownTimer from '../components/CountdownTimer';

export default function MatchDetailPage() {
  const { id } = useParams();
  const navigate = useNavigate();
  const [match, setMatch] = useState(null);
  const [loading, setLoading] = useState(true);
  const [voting, setVoting] = useState(false);

  const fetchMatchDetails = async () => {
    try {
      const response = await getMatch(id);
      setMatch(response.data);
    } catch (err) {
      console.error('Failed to load match details:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchMatchDetails();
  }, [id]);

  const handleVoteSubmit = async (result) => {
    setVoting(true);
    try {
      await placeMatchVote(match.id, result);
      
      // Update Navbar score
      window.dispatchEvent(new Event('score-updated'));
      
      // Refresh details
      await fetchMatchDetails();
    } catch (err) {
      alert(err.response?.data?.message || 'Failed to place vote.');
    } finally {
      setVoting(false);
    }
  };

  if (loading) {
    return (
      <div className="glass rounded-3xl p-8 max-w-2xl mx-auto h-96 skeleton animate-pulse"></div>
    );
  }

  if (!match) {
    return (
      <div className="glass rounded-3xl p-8 max-w-2xl mx-auto text-center text-text-muted">
        <span className="text-4xl">⚠️</span>
        <p className="mt-4 font-bold">Match not found.</p>
        <button
          onClick={() => navigate('/matches')}
          className="mt-6 px-6 py-2.5 rounded-xl bg-primary text-white font-bold text-sm cursor-pointer"
        >
          Back to Matches
        </button>
      </div>
    );
  }

  const isVoted = !!match.userVote;
  const points = match.userVote?.pointsAwarded || 0;
  const isCorrect = match.userVote?.isCorrect;

  return (
    <div className="max-w-2xl mx-auto space-y-6">
      <button
        onClick={() => navigate(-1)}
        className="text-xs font-bold text-text-muted hover:text-text transition-colors flex items-center gap-1 cursor-pointer"
      >
        ← Back
      </button>

      <div className="glass rounded-3xl p-6 md:p-8 border border-white/5 shadow-2xl relative overflow-hidden text-center stagger-children">
        <div className="absolute top-0 left-1/2 -translate-x-1/2 w-64 h-64 bg-primary/10 rounded-full blur-3xl -z-10"></div>

        {/* Match Info */}
        <div className="text-xs uppercase tracking-widest text-accent font-black">
          {match.stage} {match.group ? `• ${match.group}` : ''}
        </div>
        
        {/* Kickoff Timer */}
        <div className="mt-4">
          {match.status !== 'FINISHED' ? (
            <CountdownTimer
              targetDate={match.kickoffUtc}
              onLock={() => setMatch(prev => prev ? { ...prev, isLocked: true } : null)}
            />
          ) : (
            <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold bg-surface-light border border-white/10 text-text-muted">
              🏁 FINISHED
            </span>
          )}
        </div>

        {/* Head to Head Display */}
        <div className="flex items-center justify-around gap-4 md:gap-8 my-8">
          <div className="flex-1 flex flex-col items-center">
            <img
              src={match.homeTeam.flagUrl}
              alt={match.homeTeam.name}
              className="w-20 h-14 md:w-24 md:h-16 object-contain shadow-lg rounded border border-white/10"
            />
            <span className="font-extrabold text-base md:text-lg mt-3 text-text">
              {match.homeTeam.name}
            </span>
            <span className="text-xs text-text-muted mt-1 uppercase font-bold tracking-wider">
              {match.homeTeam.code}
            </span>
          </div>

          <div className="flex flex-col items-center justify-center">
            {match.status === 'FINISHED' || match.status === 'LIVE' ? (
              <div className="font-black text-3xl md:text-4xl tracking-wide text-text bg-surface px-5 py-2.5 rounded-2xl border border-white/5">
                {match.homeScore} - {match.awayScore}
              </div>
            ) : (
              <div className="font-black text-lg md:text-xl italic text-text-muted bg-surface px-4 py-2 rounded-full border border-white/5">
                VS
              </div>
            )}
            {match.status === 'LIVE' && (
              <span className="text-[10px] uppercase font-bold text-danger animate-pulse tracking-widest mt-2">
                IN PLAY
              </span>
            )}
          </div>

          <div className="flex-1 flex flex-col items-center">
            <img
              src={match.awayTeam.flagUrl}
              alt={match.awayTeam.name}
              className="w-20 h-14 md:w-24 md:h-16 object-contain shadow-lg rounded border border-white/10"
            />
            <span className="font-extrabold text-base md:text-lg mt-3 text-text">
              {match.awayTeam.name}
            </span>
            <span className="text-xs text-text-muted mt-1 uppercase font-bold tracking-wider">
              {match.awayTeam.code}
            </span>
          </div>
        </div>

        {/* Prediction section */}
        <div className="bg-surface/50 border border-white/5 p-6 rounded-2xl space-y-4 text-left">
          <h3 className="text-xs uppercase font-extrabold text-text-muted tracking-wider">
            Match prediction Details
          </h3>

          {match.status === 'FINISHED' ? (
            <div className="flex items-center justify-between py-2">
              <div>
                <span className="text-xs text-text-muted">Actual Outcome:</span>
                <span className="font-black text-sm block mt-1">
                  {match.result === 'Home' 
                    ? `${match.homeTeam.name} Win` 
                    : match.result === 'Away' 
                      ? `${match.awayTeam.name} Win` 
                      : 'Draw'}
                </span>
              </div>

              {isVoted ? (
                <div className="text-right">
                  <span className={`inline-block text-xs font-black uppercase tracking-wider px-3.5 py-1.5 rounded-full ${
                    isCorrect ? 'bg-success/20 text-success' : 'bg-danger/20 text-danger'
                  }`}>
                    {isCorrect ? '✓ Prediction Correct' : '✗ Prediction Incorrect'}
                  </span>
                  <span className="block text-[11px] text-text-muted font-bold mt-2">
                    {points > 0 ? `+${points} points added` : '0 points awarded'}
                  </span>
                </div>
              ) : (
                <span className="text-xs text-text-muted italic">No prediction submitted for this match.</span>
              )}
            </div>
          ) : match.isLocked ? (
            <div className="py-2">
              <p className="text-xs text-text-muted">
                Voting closed for this match.
              </p>
              {isVoted ? (
                <div className="mt-3 p-3 rounded-xl bg-primary/10 border border-primary/20 flex items-center justify-between">
                  <span className="text-xs font-semibold">Your Locked Prediction:</span>
                  <span className="text-xs font-black text-accent">
                    {match.userVote.predictedResult === 'Home' 
                      ? match.homeTeam.name 
                      : match.userVote.predictedResult === 'Away' 
                        ? match.awayTeam.name 
                        : 'Draw'}
                  </span>
                </div>
              ) : (
                <p className="text-xs text-danger font-semibold mt-2">⚠️ You did not place a prediction before kickoff.</p>
              )}
            </div>
          ) : (
            <div className="space-y-4">
              <p className="text-xs text-text-muted">
                Predict who will win or if the match will end in a draw at full-time. You can update your vote at any time before kickoff. Correct predictions award 3 points.
              </p>

              <div className="grid grid-cols-3 gap-3">
                {['Home', 'Draw', 'Away'].map((opt) => {
                  const activeVote = match.userVote?.predictedResult === opt;
                  const label = opt === 'Home' 
                    ? match.homeTeam.name 
                    : opt === 'Away' 
                      ? match.awayTeam.name 
                      : 'Draw Match';

                  return (
                    <button
                      key={opt}
                      disabled={voting}
                      onClick={() => handleVoteSubmit(opt)}
                      className={`py-4 px-2 rounded-xl font-bold text-xs tracking-wider transition-all duration-300 flex flex-col items-center gap-1.5 cursor-pointer ${
                        activeVote
                          ? 'bg-accent text-surface border border-accent hover:bg-accent-light'
                          : 'bg-surface border border-white/5 hover:border-primary text-text hover:bg-surface-light'
                      }`}
                    >
                      <span className="text-xs tracking-widest">
                        {opt === 'Home' ? 'HOME' : opt === 'Away' ? 'AWAY' : 'DRAW'}
                      </span>
                      <span className="text-[9px] text-center opacity-80 uppercase tracking-normal line-clamp-1">
                        {label}
                      </span>
                    </button>
                  );
                })}
              </div>

              {isVoted && (
                <div className="text-xs text-accent font-semibold flex items-center justify-center gap-1 pt-2 animate-checkmark">
                  <span>✓ Vote confirmed. Good luck!</span>
                </div>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
