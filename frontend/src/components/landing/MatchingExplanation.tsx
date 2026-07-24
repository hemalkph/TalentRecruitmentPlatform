import { useReveal } from './useReveal';
import { IconCheck, IconSliders } from './icons';

const MATCHED_SKILLS: readonly string[] = ['React', 'TypeScript', 'CSS', 'Accessibility'];
const DEVELOPMENT_SKILLS: readonly string[] = ['GraphQL', 'Automated testing'];

/**
 * Explains the deterministic, skill-based matching with a worked example. The
 * numbers here are fictional sample data used to illustrate the breakdown; the
 * platform presents matching to support human decisions and never hires or
 * rejects on its own.
 */
export function MatchingExplanation() {
  const ref = useReveal<HTMLDivElement>();

  return (
    <section className="lp-section lp-matching" id="matching" aria-labelledby="lp-matching-heading">
      <div className="lp-section__head">
        <p className="lp-eyebrow">Explainable matching</p>
        <h2 className="lp-section__title" id="lp-matching-heading">
          Every match shows its reasons
        </h2>
        <p className="lp-section__lead">
          Matching is deterministic and skill-based. It compares the skills and experience on a
          profile with what a role asks for, then shows exactly how the result was reached — so
          people stay in control of every hiring decision.
        </p>
      </div>

      <div className="lp-match-panel lp-reveal" ref={ref}>
        <div className="lp-match-panel__head">
          <div>
            <span className="lp-match-panel__role">Frontend Engineer</span>
            <span className="lp-match-panel__org">Example breakdown · sample data</span>
          </div>
          <div className="lp-match-panel__score">
            <span className="lp-match-panel__value">82%</span>
            <span className="lp-match-panel__caption">overall match</span>
          </div>
        </div>

        <div className="lp-match-panel__grid">
          <div className="lp-match-block">
            <h3 className="lp-match-block__title">
              <span className="lp-match-block__icon lp-match-block__icon--positive" aria-hidden="true">
                <IconCheck />
              </span>
              Matched skills
            </h3>
            <ul className="lp-tag-row">
              {MATCHED_SKILLS.map((skill) => (
                <li className="lp-tag lp-tag--positive" key={skill}>
                  {skill}
                </li>
              ))}
            </ul>
          </div>

          <div className="lp-match-block">
            <h3 className="lp-match-block__title">
              <span className="lp-match-block__icon lp-match-block__icon--neutral" aria-hidden="true">
                <IconSliders />
              </span>
              Skills to develop
            </h3>
            <ul className="lp-tag-row">
              {DEVELOPMENT_SKILLS.map((skill) => (
                <li className="lp-tag lp-tag--neutral" key={skill}>
                  {skill}
                </li>
              ))}
            </ul>
          </div>

          <div className="lp-match-block lp-match-block--wide">
            <h3 className="lp-match-block__title">Experience contribution</h3>
            <div className="lp-contribution">
              <div className="lp-contribution__bar">
                <span className="lp-contribution__fill" style={{ width: '70%' }} />
              </div>
              <span className="lp-contribution__label">
                Relevant experience adds to the score alongside matched skills.
              </span>
            </div>
          </div>
        </div>

        <p className="lp-match-panel__footnote">
          Results support human decision-making. The platform does not automatically hire or reject
          anyone.
        </p>
      </div>
    </section>
  );
}
