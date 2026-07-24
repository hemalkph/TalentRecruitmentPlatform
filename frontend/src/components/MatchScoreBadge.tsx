interface Props {
  score: number;
  coverage: number;
}

/** Band used for styling only; the numeric value is always shown as text too. */
function band(value: number): 'high' | 'medium' | 'low' {
  if (value >= 75) return 'high';
  if (value >= 40) return 'medium';
  return 'low';
}

/**
 * Shows a rule-based match score (0–100) and required-skill coverage. Values are
 * computed by the backend; this is not an AI confidence score. Both figures are
 * always shown as text so meaning is never conveyed by colour alone.
 */
export function MatchScoreBadge({ score, coverage }: Props) {
  return (
    <div className="match-scores">
      <div className={`match-stat match-stat--${band(score)}`}>
        <span className="match-stat__label">Match score</span>
        <span className="match-stat__value">{score}%</span>
      </div>
      <div className={`match-stat match-stat--${band(coverage)}`}>
        <span className="match-stat__label">Required-skill coverage</span>
        <span className="match-stat__value">{coverage}%</span>
      </div>
    </div>
  );
}
