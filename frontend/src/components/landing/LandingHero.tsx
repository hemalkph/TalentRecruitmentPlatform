import { LandingActions } from './LandingActions';
import { useReveal } from './useReveal';
import { IconCalendar, IconCheck } from './icons';

/**
 * Hero section: value proposition and primary actions on the left, an original
 * recruitment interface preview on the right. The preview is built with the
 * platform's own tokens and uses clearly-labelled example data — it is not a
 * screenshot of any real account.
 */
export function LandingHero() {
  const ref = useReveal<HTMLDivElement>();

  return (
    <section className="lp-hero" id="main-content" tabIndex={-1} aria-labelledby="lp-hero-heading">
      <div className="lp-hero__grid lp-reveal" ref={ref}>
        <div className="lp-hero__copy">
          <p className="lp-eyebrow">Recruitment, start to offer</p>
          <h1 className="lp-hero__title" id="lp-hero-heading">
            Find the right opportunity. Build the right team.
          </h1>
          <p className="lp-hero__lead">
            A connected recruitment platform that helps candidates discover suitable roles and helps
            hiring teams manage applications, interviews and decisions with clarity.
          </p>
          <LandingActions variant="hero" />
          <p className="lp-hero__note">
            Skill-based matching that explains itself — supporting your decisions, never replacing them.
          </p>
        </div>

        <div className="lp-hero__preview" aria-hidden="true">
          <div className="lp-preview-card lp-preview-card--match">
            <div className="lp-preview-card__head">
              <span className="lp-preview-card__label">Job match summary</span>
              <span className="lp-chip lp-chip--muted">Example</span>
            </div>
            <div className="lp-match-summary">
              <div className="lp-match-summary__score">
                <span className="lp-match-summary__value">82%</span>
                <span className="lp-match-summary__caption">overall match</span>
              </div>
              <div className="lp-match-summary__role">
                <span className="lp-match-summary__title">Frontend Engineer</span>
                <span className="lp-match-summary__org">Northwind Studios · Remote</span>
              </div>
            </div>
            <ul className="lp-match-summary__skills">
              <li>
                <IconCheck className="lp-inline-icon" /> React
              </li>
              <li>
                <IconCheck className="lp-inline-icon" /> TypeScript
              </li>
              <li>
                <IconCheck className="lp-inline-icon" /> Accessibility
              </li>
            </ul>
          </div>

          <div className="lp-preview-card lp-preview-card--progress">
            <span className="lp-preview-card__label">Application progress</span>
            <div className="lp-progress-track">
              <span className="lp-progress-step lp-progress-step--done">Applied</span>
              <span className="lp-progress-step lp-progress-step--current">In review</span>
              <span className="lp-progress-step">Interview</span>
              <span className="lp-progress-step">Decision</span>
            </div>
          </div>

          <div className="lp-preview-card lp-preview-card--interview">
            <span className="lp-preview-card__icon">
              <IconCalendar />
            </span>
            <div className="lp-interview-row">
              <span className="lp-interview-row__title">Upcoming interview</span>
              <span className="lp-interview-row__meta">Panel · 30 minutes · Scheduled</span>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
