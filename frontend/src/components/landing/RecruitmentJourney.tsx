import { useReveal } from './useReveal';

interface Step {
  title: string;
  description: string;
}

const JOURNEY_STEPS: readonly Step[] = [
  { title: 'Create a profile', description: 'Candidates add their skills and experience.' },
  { title: 'Discover suitable jobs', description: 'Roles surface based on matching skills.' },
  { title: 'Submit an application', description: 'Candidates apply and track their status.' },
  { title: 'Review and compare candidates', description: 'Recruiters review and rank applicants.' },
  { title: 'Schedule interviews', description: 'Hiring teams arrange and share interviews.' },
  { title: 'Evaluate and decide', description: 'Structured evaluations inform the decision.' },
];

/**
 * The end-to-end recruitment flow as an ordered list of stages. Rendered as a
 * horizontal flow on wider screens and a vertical flow on mobile.
 */
export function RecruitmentJourney() {
  const ref = useReveal<HTMLOListElement>();

  return (
    <section className="lp-section lp-journey" id="how-it-works" aria-labelledby="lp-journey-heading">
      <div className="lp-section__head">
        <h2 className="lp-section__title" id="lp-journey-heading">
          How recruitment works, step by step
        </h2>
        <p className="lp-section__lead">
          One clear path from a candidate&apos;s first profile to a hiring team&apos;s final decision.
        </p>
      </div>

      <ol className="lp-journey__steps lp-reveal" ref={ref}>
        {JOURNEY_STEPS.map((step, index) => (
          <li className="lp-journey__step" key={step.title}>
            <span className="lp-journey__number" aria-hidden="true">
              {index + 1}
            </span>
            <div className="lp-journey__body">
              <h3 className="lp-journey__step-title">{step.title}</h3>
              <p className="lp-journey__step-text">{step.description}</p>
            </div>
          </li>
        ))}
      </ol>
    </section>
  );
}
