import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { matchingService } from '../services/matchingService';
import { ApiError } from '../services/apiClient';
import { MatchScoreBadge } from '../components/MatchScoreBadge';
import { SkillMatchBreakdown } from '../components/SkillMatchBreakdown';
import type { JobMatch } from '../types/matching';

export function JobMatchPage() {
  const { jobId } = useParams<{ jobId: string }>();
  const [match, setMatch] = useState<JobMatch | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [needsProfile, setNeedsProfile] = useState(false);

  useEffect(() => {
    if (!jobId) return;
    let active = true;
    (async () => {
      try {
        const result = await matchingService.getJobMatch(jobId);
        if (active) setMatch(result);
      } catch (err) {
        if (!active) return;
        if (err instanceof ApiError && err.status === 409) {
          setNeedsProfile(true);
        } else if (err instanceof ApiError && err.status === 404) {
          setError('This job is not available for matching.');
        } else {
          setError(err instanceof ApiError ? err.message : 'Failed to load the match.');
        }
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [jobId]);

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Your match</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to={jobId ? `/jobs/${jobId}` : '/jobs'}>
            Back to job details
          </Link>
        </header>

        {loading ? (
          <p className="auth-status-screen">Calculating your match…</p>
        ) : needsProfile ? (
          <section className="candidate-card">
            <p className="auth-alert" role="alert">
              Create a candidate profile with your skills before viewing job matches.
            </p>
            <Link className="auth-button" to="/candidate/profile">Go to my profile</Link>
          </section>
        ) : error ? (
          <p className="auth-alert" role="alert">{error}</p>
        ) : match ? (
          <>
            <section className="candidate-card job-details">
              <div className="job-details__head">
                <h2 className="job-details__title">{match.jobTitle}</h2>
                <p className="job-card__org">{match.organizationName} · {match.departmentName}</p>
              </div>

              <MatchScoreBadge score={match.score} coverage={match.requiredSkillCoveragePercentage} />

              <p className="match-summary">{match.summary}</p>

              <dl className="job-details__facts">
                <div><dt>Required skills matched</dt><dd>{match.requiredSkillsMatched} of {match.requiredSkillsTotal}</dd></div>
                <div><dt>Preferred skills matched</dt><dd>{match.preferredSkillsMatched} of {match.preferredSkillsTotal}</dd></div>
              </dl>

              {match.missingRequiredSkills.length > 0 && (
                <div className="job-details__section">
                  <h3 className="candidate-section-title">Missing required skills</h3>
                  <ul className="job-skill-tags">
                    {match.missingRequiredSkills.map((name) => (
                      <li key={name} className="job-skill-tag skill-tag--missing">{name}</li>
                    ))}
                  </ul>
                </div>
              )}

              <div className="app-actions">
                <Link className="auth-button" to={`/jobs/${match.jobPostingId}/apply`}>
                  Apply for this job
                </Link>
              </div>
            </section>

            <section className="candidate-card">
              <h2 className="candidate-section-title">Skill breakdown</h2>
              <p className="candidate-empty">
                This is a rule-based, weighted match — not an AI score. Each skill contributes by its
                importance (required or preferred) and how well your experience meets the requirement.
              </p>
              <SkillMatchBreakdown breakdown={match.skillBreakdown} />
            </section>
          </>
        ) : null}
      </div>
    </main>
  );
}
