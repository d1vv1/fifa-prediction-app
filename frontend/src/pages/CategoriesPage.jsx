import { useEffect, useState } from 'react';
import { getCategories, getTeams, placeCategoryVote } from '../services/api';

export default function CategoriesPage() {
  const [categories, setCategories] = useState([]);
  const [teams, setTeams] = useState([]);
  const [loading, setLoading] = useState(true);
  const [submittingId, setSubmittingId] = useState(null);
  
  // Track form values locally per category
  const [predictions, setPredictions] = useState({});

  const loadData = async () => {
    try {
      const [catRes, teamsRes] = await Promise.all([getCategories(), getTeams()]);
      setCategories(catRes.data);
      setTeams(teamsRes.data);

      // Initialize prediction values from user votes
      const initial = {};
      catRes.data.forEach((c) => {
        initial[c.id] = c.userVote?.predictedAnswer || '';
      });
      setPredictions(initial);
    } catch (err) {
      console.error('Failed to load categories/teams:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, []);

  const handleChange = (categoryId, value) => {
    setPredictions((prev) => ({
      ...prev,
      [categoryId]: value,
    }));
  };

  const handleSubmit = async (categoryId) => {
    const answer = predictions[categoryId];
    if (!answer || !answer.trim()) {
      alert('Prediction cannot be empty');
      return;
    }

    setSubmittingId(categoryId);
    try {
      await placeCategoryVote(categoryId, answer.trim());
      
      // Update Navbar score
      window.dispatchEvent(new Event('score-updated'));
      
      // Reload categories
      const response = await getCategories();
      setCategories(response.data);
      
      alert('Prediction saved successfully!');
    } catch (err) {
      alert(err.response?.data?.message || 'Failed to submit prediction.');
    } finally {
      setSubmittingId(null);
    }
  };

  if (loading) {
    return (
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6 animate-pulse">
        {[...Array(4)].map((_, i) => (
          <div key={i} className="glass rounded-3xl p-6 h-48 skeleton"></div>
        ))}
      </div>
    );
  }

  // Separate global predictions and group stage predictions
  const tournamentPredictions = categories.filter((c) => !c.name.startsWith('Group'));
  const groupPredictions = categories.filter((c) => c.name.startsWith('Group'));

  return (
    <div className="space-y-8">
      {/* Header */}
      <div>
        <h1 className="text-3xl font-extrabold tracking-wide text-text bg-gradient-to-r from-accent to-accent-light bg-clip-text text-transparent">
          TOURNAMENT PREDICTIONS
        </h1>
        <p className="text-text-muted mt-1 text-sm">
          Predict broad tournament outcomes and group winners. These carry massive points!
        </p>
      </div>

      {/* Section 1: Tournament Predictions */}
      <div className="space-y-4">
        <h2 className="text-xl font-bold tracking-wide text-text-muted uppercase">
          🏆 Major Awards & Outcomes
        </h2>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-6 stagger-children">
          {tournamentPredictions.map((c) => (
            <CategoryCard
              key={c.id}
              category={c}
              teams={teams}
              value={predictions[c.id] || ''}
              submitting={submittingId === c.id}
              onChange={(val) => handleChange(c.id, val)}
              onSubmit={() => handleSubmit(c.id)}
            />
          ))}
        </div>
      </div>

      {/* Section 2: Group Stage Predictions */}
      <div className="space-y-4">
        <h2 className="text-xl font-bold tracking-wide text-text-muted uppercase">
          ⚽ Group Stage Winners
        </h2>
        <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-6 stagger-children">
          {groupPredictions.map((c) => {
            // Filter teams belonging to this specific group
            // Category name: "Group A Winner" -> extract "Group A"
            const groupName = c.name.replace(' Winner', '');
            const groupTeams = teams.filter((t) => t.group === groupName);

            return (
              <CategoryCard
                key={c.id}
                category={c}
                teams={groupTeams}
                value={predictions[c.id] || ''}
                submitting={submittingId === c.id}
                onChange={(val) => handleChange(c.id, val)}
                onSubmit={() => handleSubmit(c.id)}
              />
            );
          })}
        </div>
      </div>
    </div>
  );
}

// Inner helper component for category prediction cards
function CategoryCard({ category, teams, value, submitting, onChange, onSubmit }) {
  const hasVote = !!category.userVote;
  const isCorrect = category.userVote?.isCorrect;
  const points = category.userVote?.pointsAwarded || 0;

  return (
    <div
      className={`glass rounded-3xl p-6 flex flex-col justify-between border shadow-lg hover:shadow-xl transition-all duration-300 ${
        category.resolvedAt
          ? isCorrect
            ? 'border-success/30 bg-success/5'
            : hasVote
              ? 'border-danger/30 bg-danger/5'
              : 'border-white/5'
          : category.isLocked
            ? 'border-white/5 opacity-90'
            : hasVote
              ? 'border-primary-light/30 bg-primary/5'
              : 'border-white/5'
      }`}
    >
      {/* Category Name & Points */}
      <div className="flex justify-between items-start mb-4">
        <div>
          <h3 className="font-extrabold text-base text-text">{category.name}</h3>
          <p className="text-[11px] text-text-muted mt-1 leading-relaxed max-w-[280px]">
            {category.description}
          </p>
        </div>
        <span className="px-3 py-1 bg-accent/15 text-accent border border-accent/20 rounded-full font-bold text-[10px] tracking-wide uppercase shrink-0">
          ★ {category.pointsValue} pts
        </span>
      </div>

      {/* Prediction Input Form */}
      <div className="mt-4 pt-4 border-t border-white/5 space-y-4">
        {category.resolvedAt ? (
          /* Resolved View */
          <div className="flex items-center justify-between text-xs">
            <div>
              <span className="text-text-muted block font-semibold uppercase tracking-wider text-[10px]">
                Correct Answer
              </span>
              <span className="font-bold text-text text-sm mt-0.5 block">{category.correctAnswer}</span>
            </div>

            {hasVote ? (
              <div className="text-right">
                <span className={`inline-block font-black uppercase tracking-wider px-3 py-1 rounded-full ${
                  isCorrect ? 'bg-success/20 text-success' : 'bg-danger/20 text-danger'
                }`}>
                  {isCorrect ? '✓ Correct' : '✗ Incorrect'}
                </span>
                <span className="block text-[10px] text-text-muted mt-1 font-bold">
                  {points > 0 ? `+${points} points earned` : '0 points awarded'}
                </span>
              </div>
            ) : (
              <span className="text-text-muted italic">No prediction submitted</span>
            )}
          </div>
        ) : category.isLocked ? (
          /* Locked View */
          <div className="flex justify-between items-center text-xs">
            <span className="text-text-muted italic">Prediction locked at kickoff</span>
            {hasVote ? (
              <div className="bg-surface/50 px-3 py-1.5 rounded-lg border border-white/5 font-bold text-accent">
                {category.userVote.predictedAnswer}
              </div>
            ) : (
              <span className="text-danger font-semibold">Missed prediction window</span>
            )}
          </div>
        ) : (
          /* Active Interactive View */
          <div className="space-y-3">
            <label className="text-[10px] uppercase font-bold tracking-wider text-text-muted block">
              Place Prediction
            </label>

            <div className="flex gap-2">
              {category.answerType === 'Team' ? (
                <select
                  value={value}
                  onChange={(e) => onChange(e.target.value)}
                  className="flex-1 glass-light px-3 py-2.5 rounded-xl border border-white/5 text-xs font-semibold text-text focus:outline-none focus:border-primary focus:ring-1 focus:ring-primary transition-all duration-300"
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
                  type="text"
                  value={value}
                  onChange={(e) => onChange(e.target.value)}
                  placeholder="Type player name..."
                  className="flex-1 glass-light px-3 py-2.5 rounded-xl border border-white/5 text-xs font-semibold text-text focus:outline-none focus:border-primary focus:ring-1 focus:ring-primary transition-all duration-300 placeholder:text-text-muted/65"
                />
              )}

              <button
                disabled={submitting}
                onClick={onSubmit}
                className="px-4 py-2.5 rounded-xl bg-primary hover:bg-primary-dark disabled:bg-primary-dark/50 text-white font-bold text-xs tracking-wider transition-all duration-300 cursor-pointer shadow-md shrink-0"
              >
                {submitting ? 'Saving...' : hasVote ? 'Update' : 'Save'}
              </button>
            </div>

            {hasVote && (
              <p className="text-[10px] text-accent font-semibold flex items-center gap-1 animate-checkmark justify-end">
                ✓ Saved prediction: <span className="underline">{category.userVote.predictedAnswer}</span>
              </p>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
