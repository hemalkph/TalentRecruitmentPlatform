import { useReveal } from './useReveal';
import { IconCheck } from './icons';

interface Feature {
  title: string;
  description: string;
}

const EMPLOYER_FEATURES: readonly Feature[] = [
  { title: 'Vacancy management', description: 'Create, edit and publish job openings.' },
  { title: 'Applicant review', description: 'Open each application and review candidate details.' },
  { title: 'Candidate ranking', description: 'Rank applicants for a role by how well their skills match.' },
  { title: 'Application stages', description: 'Move applications through clear recruitment stages.' },
  { title: 'Interviews', description: 'Schedule interviews and share the details with your team.' },
  { title: 'Evaluations', description: 'Collect structured interview evaluations from hiring managers.' },
  { title: 'Analytics', description: 'Review recruitment analytics across jobs and applications.' },
];

const EXAMPLE_PIPELINE: readonly { stage: string; count: number }[] = [
  { stage: 'Applied', count: 24 },
  { stage: 'In review', count: 11 },
  { stage: 'Interview', count: 5 },
  { stage: 'Offer', count: 2 },
];

const EXAMPLE_RANKING: readonly { label: string; match: number }[] = [
  { label: 'Applicant A', match: 88 },
  { label: 'Applicant B', match: 79 },
  { label: 'Applicant C', match: 71 },
];

/**
 * Hiring-team capabilities with an example pipeline-and-ranking preview. The
 * ranking uses anonymous placeholder labels so no personal data is implied.
 */
export function EmployerExperience() {
  const ref = useReveal<HTMLDivElement>();

  return (
    <section className="lp-section lp-split" id="employers" aria-labelledby="lp-employers-heading">
      <div className="lp-split__grid lp-split__grid--reverse lp-reveal" ref={ref}>
        <div className="lp-split__copy">
          <p className="lp-eyebrow">For employers and hiring teams</p>
          <h2 className="lp-section__title" id="lp-employers-heading">
            Manage vacancies, applicants and interviews in one place
          </h2>
          <p className="lp-section__lead">
            From publishing a role to comparing candidates and recording evaluations, every step of
            your hiring process stays organised and reviewable.
          </p>
          <ul className="lp-feature-list lp-feature-list--two-col">
            {EMPLOYER_FEATURES.map((feature) => (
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
              <span className="lp-preview-card__label">Recruitment pipeline</span>
              <span className="lp-chip lp-chip--muted">Example</span>
            </div>
            <ul className="lp-pipeline">
              {EXAMPLE_PIPELINE.map((stage) => (
                <li className="lp-pipeline__stage" key={stage.stage}>
                  <span className="lp-pipeline__count">{stage.count}</span>
                  <span className="lp-pipeline__label">{stage.stage}</span>
                </li>
              ))}
            </ul>
          </div>

          <div className="lp-preview-card">
            <span className="lp-preview-card__label">Ranked applicants</span>
            <ul className="lp-reco-list">
              {EXAMPLE_RANKING.map((item, index) => (
                <li className="lp-reco-list__item" key={item.label}>
                  <span className="lp-reco-list__rank">{index + 1}</span>
                  <span className="lp-reco-list__role">{item.label}</span>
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
