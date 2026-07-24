import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { interviewService } from '../services/interviewService';
import { ApiError } from '../services/apiClient';
import {
  EVALUATION_RECOMMENDATIONS,
  EVALUATION_RECOMMENDATION_LABELS,
} from '../types/interview';
import type {
  EvaluationRecommendation,
  HiringManagerInterviewDetails,
  InterviewEvaluation,
} from '../types/interview';

const SCORE_OPTIONS = [1, 2, 3, 4, 5];
const SCORE_HINTS: Record<number, string> = {
  1: 'Poor',
  2: 'Below expectations',
  3: 'Adequate',
  4: 'Strong',
  5: 'Excellent',
};

interface ScoreFieldProps {
  id: string;
  label: string;
  value: number;
  onChange: (value: number) => void;
  disabled: boolean;
}

function ScoreField({ id, label, value, onChange, disabled }: ScoreFieldProps) {
  return (
    <label className="auth-field score-field" htmlFor={id}>
      <span>{label} (1–5)</span>
      <select id={id} value={value} onChange={(e) => onChange(Number(e.target.value))} disabled={disabled}>
        {SCORE_OPTIONS.map((n) => (
          <option key={n} value={n}>{n} — {SCORE_HINTS[n]}</option>
        ))}
      </select>
    </label>
  );
}

export function SubmitInterviewEvaluationPage() {
  const { interviewId } = useParams<{ interviewId: string }>();
  const [interview, setInterview] = useState<HiringManagerInterviewDetails | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');

  const [technical, setTechnical] = useState(3);
  const [communication, setCommunication] = useState(3);
  const [problemSolving, setProblemSolving] = useState(3);
  const [cultureFit, setCultureFit] = useState(3);
  const [recommendation, setRecommendation] = useState<EvaluationRecommendation>('Neutral');
  const [strengths, setStrengths] = useState('');
  const [concerns, setConcerns] = useState('');
  const [comments, setComments] = useState('');

  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState('');
  const [result, setResult] = useState<InterviewEvaluation | null>(null);

  const load = useCallback(async () => {
    if (!interviewId) return;
    setLoading(true);
    setLoadError('');
    try {
      setInterview(await interviewService.getAssignedInterview(interviewId));
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setLoadError('This interview was not found, or it is not assigned to you.');
      } else {
        setLoadError(err instanceof ApiError ? err.message : 'Failed to load the interview.');
      }
    } finally {
      setLoading(false);
    }
  }, [interviewId]);

  useEffect(() => { void load(); }, [load]);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!interviewId) return;
    setSubmitError('');
    setSubmitting(true);
    try {
      const evaluation = await interviewService.submitEvaluation(interviewId, {
        technicalScore: technical,
        communicationScore: communication,
        problemSolvingScore: problemSolving,
        cultureFitScore: cultureFit,
        recommendation,
        strengths: strengths.trim() === '' ? null : strengths.trim(),
        concerns: concerns.trim() === '' ? null : concerns.trim(),
        comments: comments.trim() === '' ? null : comments.trim(),
      });
      setResult(evaluation);
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) {
        setSubmitError('An evaluation has already been submitted, or this interview cannot be evaluated yet.');
      } else if (err instanceof ApiError && err.status === 404) {
        setSubmitError('This interview was not found, or it is not assigned to you.');
      } else if (err instanceof ApiError && err.status === 400) {
        setSubmitError(err.message || 'Please review the scores and recommendation and try again.');
      } else {
        setSubmitError(err instanceof ApiError ? err.message : 'Failed to submit the evaluation.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  const alreadyEvaluated = interview?.evaluation != null;

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Submit evaluation</h1>
          </div>
          {interviewId && (
            <Link className="auth-button auth-button--ghost" to={`/hiring-manager/interviews/${interviewId}`}>
              Back to interview
            </Link>
          )}
        </header>

        {loading ? (
          <p className="auth-status-screen">Loading interview…</p>
        ) : loadError ? (
          <p className="auth-alert" role="alert">{loadError}</p>
        ) : result ? (
          <section className="candidate-card">
            <h2 className="candidate-section-title">Evaluation submitted</h2>
            <p className="auth-success" role="status">
              Thank you. Your evaluation was recorded and the interview is now marked completed.
            </p>
            <dl className="job-details__facts">
              <div>
                <dt>Overall average (calculated by the server)</dt>
                <dd>{result.averageScore.toFixed(2)} / 5</dd>
              </div>
              <div>
                <dt>Recommendation</dt>
                <dd>{EVALUATION_RECOMMENDATION_LABELS[result.recommendation]}</dd>
              </div>
            </dl>
            <Link className="auth-button" to={`/hiring-manager/interviews/${interviewId}`}>
              Back to interview
            </Link>
          </section>
        ) : alreadyEvaluated ? (
          <section className="candidate-card">
            <p className="candidate-empty">
              An evaluation has already been submitted for this interview.
            </p>
            <Link className="auth-button" to={`/hiring-manager/interviews/${interviewId}`}>
              View interview
            </Link>
          </section>
        ) : (
          <section className="candidate-card">
            {interview && (
              <p className="job-card__org">
                Evaluating {interview.candidateName} · {interview.jobTitle} · Round {interview.roundNumber}
              </p>
            )}
            <form className="interview-form" onSubmit={submit} noValidate>
              {submitError && <p className="auth-alert" role="alert">{submitError}</p>}
              <p className="candidate-empty">
                The overall average is calculated by the server from your four category scores — you
                do not enter it.
              </p>

              <div className="score-grid">
                <ScoreField id="score-technical" label="Technical" value={technical} onChange={setTechnical} disabled={submitting} />
                <ScoreField id="score-communication" label="Communication" value={communication} onChange={setCommunication} disabled={submitting} />
                <ScoreField id="score-problem" label="Problem solving" value={problemSolving} onChange={setProblemSolving} disabled={submitting} />
                <ScoreField id="score-culture" label="Culture fit" value={cultureFit} onChange={setCultureFit} disabled={submitting} />
              </div>

              <label className="auth-field" htmlFor="recommendation">
                <span>Recommendation</span>
                <select
                  id="recommendation"
                  value={recommendation}
                  onChange={(e) => setRecommendation(e.target.value as EvaluationRecommendation)}
                  disabled={submitting}
                >
                  {EVALUATION_RECOMMENDATIONS.map((r) => (
                    <option key={r} value={r}>{EVALUATION_RECOMMENDATION_LABELS[r]}</option>
                  ))}
                </select>
              </label>

              <label className="auth-field" htmlFor="strengths">
                <span>Strengths (optional)</span>
                <textarea id="strengths" rows={3} maxLength={2000} value={strengths} onChange={(e) => setStrengths(e.target.value)} disabled={submitting} />
              </label>
              <label className="auth-field" htmlFor="concerns">
                <span>Concerns (optional)</span>
                <textarea id="concerns" rows={3} maxLength={2000} value={concerns} onChange={(e) => setConcerns(e.target.value)} disabled={submitting} />
              </label>
              <label className="auth-field" htmlFor="comments">
                <span>Additional comments (optional)</span>
                <textarea id="comments" rows={3} maxLength={3000} value={comments} onChange={(e) => setComments(e.target.value)} disabled={submitting} />
              </label>

              <div className="interview-form__actions">
                <button type="submit" className="auth-button" disabled={submitting}>
                  {submitting ? 'Submitting…' : 'Submit evaluation'}
                </button>
              </div>
              <p className="candidate-empty">
                Submitting an evaluation does not automatically select or reject the candidate — the
                recruiter continues to manage the application status.
              </p>
            </form>
          </section>
        )}
      </div>
    </main>
  );
}
