import { EVALUATION_RECOMMENDATION_LABELS } from '../types/interview';
import type { InterviewEvaluation } from '../types/interview';
import { formatDateTime } from '../utils/jobFormat';

/**
 * Read-only display of a submitted interview evaluation, for the assigned hiring
 * manager (their own) and the job-owning recruiter. Never shown to candidates.
 * Scores are shown as "n / 5" text (not colour alone) for accessibility.
 */
export function InterviewEvaluationPanel({ evaluation }: { evaluation: InterviewEvaluation }) {
  const scores: { label: string; value: number }[] = [
    { label: 'Technical', value: evaluation.technicalScore },
    { label: 'Communication', value: evaluation.communicationScore },
    { label: 'Problem solving', value: evaluation.problemSolvingScore },
    { label: 'Culture fit', value: evaluation.cultureFitScore },
  ];

  return (
    <div className="evaluation-panel">
      <dl className="evaluation-panel__scores">
        {scores.map((s) => (
          <div key={s.label} className="evaluation-panel__score">
            <dt>{s.label}</dt>
            <dd>{s.value} / 5</dd>
          </div>
        ))}
        <div className="evaluation-panel__score evaluation-panel__score--average">
          <dt>Average</dt>
          <dd>{evaluation.averageScore.toFixed(2)} / 5</dd>
        </div>
        <div className="evaluation-panel__score">
          <dt>Recommendation</dt>
          <dd>{EVALUATION_RECOMMENDATION_LABELS[evaluation.recommendation]}</dd>
        </div>
      </dl>

      {evaluation.strengths && (
        <div className="evaluation-panel__section">
          <h4>Strengths</h4>
          <p>{evaluation.strengths}</p>
        </div>
      )}
      {evaluation.concerns && (
        <div className="evaluation-panel__section">
          <h4>Concerns</h4>
          <p>{evaluation.concerns}</p>
        </div>
      )}
      {evaluation.comments && (
        <div className="evaluation-panel__section">
          <h4>Comments</h4>
          <p>{evaluation.comments}</p>
        </div>
      )}

      <p className="evaluation-panel__meta">
        Submitted by {evaluation.evaluatorName} on {formatDateTime(evaluation.submittedAtUtc)}
      </p>
    </div>
  );
}
