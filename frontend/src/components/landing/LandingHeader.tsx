import { useEffect, useId, useState } from 'react';
import { LandingActions } from './LandingActions';
import { IconClose, IconMenu } from './icons';

interface NavLink {
  label: string;
  href: string;
}

const NAV_LINKS: readonly NavLink[] = [
  { label: 'Home', href: '#top' },
  { label: 'Platform', href: '#platform' },
  { label: 'For Candidates', href: '#candidates' },
  { label: 'For Employers', href: '#employers' },
  { label: 'How It Works', href: '#how-it-works' },
];

/**
 * Public landing header: platform wordmark, in-page section anchors and the
 * authentication-aware actions. On small screens the navigation collapses into
 * a keyboard-accessible disclosure menu.
 */
export function LandingHeader() {
  const [menuOpen, setMenuOpen] = useState(false);
  const [scrolled, setScrolled] = useState(false);
  const menuId = useId();

  // Close the mobile menu on Escape for keyboard users.
  useEffect(() => {
    if (!menuOpen) return;
    const handleKeydown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setMenuOpen(false);
    };
    window.addEventListener('keydown', handleKeydown);
    return () => window.removeEventListener('keydown', handleKeydown);
  }, [menuOpen]);

  // Give the fixed header a solid, blurred background once the page scrolls.
  useEffect(() => {
    const handleScroll = () => setScrolled(window.scrollY > 8);
    handleScroll();
    window.addEventListener('scroll', handleScroll, { passive: true });
    return () => window.removeEventListener('scroll', handleScroll);
  }, []);

  const headerClass = `lp-header${scrolled || menuOpen ? ' lp-header--solid' : ''}`;

  return (
    <header className={headerClass}>
      <div className="lp-header__inner">
        <a className="lp-brand" href="#top">
          <span className="lp-brand__mark" aria-hidden="true">
            TR
          </span>
          <span className="lp-brand__name">
            <span className="lp-brand__name-strong">Talent Recruitment</span>
            <span className="lp-brand__name-accent">Platform</span>
          </span>
        </a>

        <nav className="lp-nav lp-nav--desktop" aria-label="Primary">
          <ul className="lp-nav__list">
            {NAV_LINKS.map((link) => (
              <li key={link.href}>
                <a className="lp-nav__link" href={link.href}>
                  {link.label}
                </a>
              </li>
            ))}
          </ul>
        </nav>

        <div className="lp-header__actions">
          <LandingActions variant="header" />
        </div>

        <button
          type="button"
          className="lp-header__toggle"
          aria-expanded={menuOpen}
          aria-controls={menuId}
          onClick={() => setMenuOpen((open) => !open)}
        >
          {menuOpen ? <IconClose /> : <IconMenu />}
          <span className="lp-sr-only">{menuOpen ? 'Close menu' : 'Open menu'}</span>
        </button>
      </div>

      <div
        id={menuId}
        className={`lp-mobile-menu${menuOpen ? ' lp-mobile-menu--open' : ''}`}
        hidden={!menuOpen}
      >
        <nav aria-label="Mobile" className="lp-mobile-menu__nav">
          <ul className="lp-mobile-menu__list">
            {NAV_LINKS.map((link) => (
              <li key={link.href}>
                <a
                  className="lp-mobile-menu__link"
                  href={link.href}
                  onClick={() => setMenuOpen(false)}
                >
                  {link.label}
                </a>
              </li>
            ))}
          </ul>
          <div className="lp-mobile-menu__actions">
            <LandingActions variant="mobile" onNavigate={() => setMenuOpen(false)} />
          </div>
        </nav>
      </div>
    </header>
  );
}
