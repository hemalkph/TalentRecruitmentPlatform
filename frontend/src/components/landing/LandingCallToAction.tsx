import { LandingActions } from './LandingActions';
import { useReveal } from './useReveal';

/**
 * Closing call to action. The actions are authentication-aware: signed-out
 * visitors are invited to create an account or sign in, while signed-in
 * visitors are pointed to their dashboard.
 */
export function LandingCallToAction() {
  const ref = useReveal<HTMLDivElement>();

  return (
    <section className="lp-section lp-cta" aria-labelledby="lp-cta-heading">
      <div className="lp-cta__panel lp-reveal" ref={ref}>
        <h2 className="lp-cta__title" id="lp-cta-heading">
          Ready to take the next step?
        </h2>
        <p className="lp-cta__lead">
          Create an account to build your profile and start applying, or sign in to pick up where
          you left off.
        </p>
        <LandingActions variant="cta" />
      </div>
    </section>
  );
}
