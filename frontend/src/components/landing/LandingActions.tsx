import { Link } from 'react-router-dom';
import { useAuth } from '../../contexts/useAuth';
import { IconArrowRight } from './icons';

/** Route of the existing role-aware dashboard. */
export const DASHBOARD_PATH = '/dashboard';

type ActionsVariant = 'hero' | 'header' | 'cta' | 'mobile';

/**
 * Authentication-aware call-to-action group used in the header, hero, final CTA
 * and mobile menu. Unauthenticated visitors see "Create account" and "Sign in";
 * signed-in visitors instead see a single "Go to dashboard" action that routes
 * to the existing role-aware dashboard. While the session is still initialising
 * the signed-out actions are shown, which never expose protected areas.
 */
export function LandingActions({
  variant,
  onNavigate,
}: {
  variant: ActionsVariant;
  onNavigate?: () => void;
}) {
  const { status } = useAuth();
  const authenticated = status === 'authenticated';
  const block = variant === 'mobile';
  const primaryClass = `lp-btn lp-btn--primary${block ? ' lp-btn--block' : ''}`;
  const ghostClass = `lp-btn lp-btn--ghost${block ? ' lp-btn--block' : ''}`;

  return (
    <div className={`lp-actions lp-actions--${variant}`}>
      {authenticated ? (
        <Link className={primaryClass} to={DASHBOARD_PATH} onClick={onNavigate}>
          Go to dashboard
          <IconArrowRight className="lp-btn__icon" />
        </Link>
      ) : (
        <>
          <Link className={primaryClass} to="/register" onClick={onNavigate}>
            Create account
            <IconArrowRight className="lp-btn__icon" />
          </Link>
          <Link className={ghostClass} to="/login" onClick={onNavigate}>
            Sign in
          </Link>
        </>
      )}
    </div>
  );
}
