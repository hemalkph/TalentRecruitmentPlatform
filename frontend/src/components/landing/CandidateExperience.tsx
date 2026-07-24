import { useReveal } from './useReveal';
import { IconCheck } from './icons';

interface Feature {
  title: string;
  description: string;
}

const CANDIDATE_FEATURES: readonly Feature[] = [
  { title: 'Profile and skills', description: 'Build a profile with your skills and experience.' },
  { title: 'Job discovery', description: 'Browse open roles and read full job details.' },
  { title: 'Applications', description: 'Apply to roles and keep every submission in one place.' },
  { title: 'Application tracking', description: 'Follow each application through its status history.' },
  { title: 'Recommendations', description: 'See roles suggested from the skills on your profile.' },
  { title: 'Interview information', description: 'View the interviews scheduled for your applications.' },
];

const EXAMPLE_RECOMMENDATIONS: readonly { role: string; match: number }[] = [
  { role: 'Frontend Engineer', match: 82 },
  { role: 'UI Engineer', match: 74 },
  { role: 'Product Designer', match: 61 },
];

/**
 * Candidate-facing capabilities on the left with an example profile-and-
 * recommendations preview on the right. Only capabilities that exist in the
 * product are listed.
 */
export function CandidateExperience() {
  const ref = useReveal<HTMLDivElement>();

  return (
    <section className="lp-section lp-split" id="candidates" aria-labelledby="lp-candidates-heading">
      <div className="lp-split__grid lp-reveal" ref={ref}>
        <div className="lp-split__copy">
          <p className="lp-eyebrow">For candidates</p>
          <h2 className="lp-section__title" id="lp-candidates-heading">
            Everything you need to find and follow the right role
          </h2>
          <p className="lp-section__lead">
            Keep your profile, applications and interviews together, and see how your skills line up
            with each opportunity.
          </p>
          <ul className="lp-feature-list">
            {CANDIDATE_FEATURES.map((feature) => (
              <li className="lp-feature-list__item" key={feature.title}>
                <span className="lp-feature-list__mark" aria-hidden="true">
                  <IconCheck />
                </span>
                <span>
                  <span className="lp-feature-list__title">{feature.title}</span>
                  <span className="lp-feature-list__text">{feature.description}</span>
                </span>
              </li>
            ))}
          </ul>
        </div>

        <div className="lp-split__visual" aria-hidden="true">
          <div className="lp-preview-card">
            <div className="lp-preview-card__head">
              <span className="lp-preview-card__label">Profile completion</span>
              <span className="lp-chip lp-chip--muted">Example</span>
            </div>
            <div className="lp-completion">
              <div className="lp-completion__bar">
                <span className="lp-completion__fill" style={{ width: '80%' }} />
              </div>
              <span className="lp-completion__value">80% complete</span>
            </div>
            <p className="lp-completion__hint">Add two more skills to strengthen your recommendations.</p>
          </div>

          <div className="lp-preview-card">
            <span className="lp-preview-card__label">Recommended for you</span>
            <ul className="lp-reco-list">
              {EXAMPLE_RECOMMENDATIONS.map((item) => (
                <li className="lp-reco-list__item" key={item.role}>
                  <span className="lp-reco-list__role">{item.role}</span>
                  <span className="lp-reco-list__meter">
                    <span className="lp-reco-list__fill" style={{ width: `${item.match}%` }} />
                  </span>
                  <span className="lp-reco-list__match">{item.match}%</span>
                </li>
              ))}
            </ul>
          </div>
        </div>
      </div>
    </section>
  );
}
