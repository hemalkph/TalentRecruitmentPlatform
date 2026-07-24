import { Link } from 'react-router-dom';

interface FooterLink {
  label: string;
  href: string;
  /** Internal router link when true; in-page anchor otherwise. */
  route?: boolean;
}

interface FooterColumn {
  heading: string;
  links: readonly FooterLink[];
}

const FOOTER_COLUMNS: readonly FooterColumn[] = [
  {
    heading: 'For candidates',
    links: [
      { label: 'For Candidates', href: '#candidates' },
      { label: 'How It Works', href: '#how-it-works' },
      { label: 'Create account', href: '/register', route: true },
    ],
  },
  {
    heading: 'For hiring teams',
    links: [
      { label: 'For Employers', href: '#employers' },
      { label: 'Explainable matching', href: '#matching' },
      { label: 'Platform', href: '#platform' },
    ],
  },
  {
    heading: 'Account',
    links: [
      { label: 'Sign in', href: '/login', route: true },
      { label: 'Create account', href: '/register', route: true },
    ],
  },
  {
    heading: 'On this page',
    links: [
      { label: 'Platform', href: '#platform' },
      { label: 'Roles', href: '#roles' },
      { label: 'Security', href: '#security' },
    ],
  },
];

/** Landing footer with grouped navigation, copyright and a project notice. */
export function LandingFooter() {
  const year = new Date().getFullYear();

  return (
    <footer className="lp-footer">
      <div className="lp-footer__top">
        <div className="lp-footer__brand">
          <a className="lp-brand" href="#top">
            <span className="lp-brand__mark" aria-hidden="true">
              TR
            </span>
            <span className="lp-brand__name">Talent Recruitment Platform</span>
          </a>
          <p className="lp-footer__tagline">
            A connected recruitment platform for candidates, recruiters, hiring managers and
            administrators.
          </p>
        </div>

        <nav className="lp-footer__columns" aria-label="Footer">
          {FOOTER_COLUMNS.map((column) => (
            <div className="lp-footer__column" key={column.heading}>
              <h2 className="lp-footer__heading">{column.heading}</h2>
              <ul className="lp-footer__list">
                {column.links.map((link) => (
                  <li key={`${column.heading}-${link.label}-${link.href}`}>
                    {link.route ? (
                      <Link className="lp-footer__link" to={link.href}>
                        {link.label}
                      </Link>
                    ) : (
                      <a className="lp-footer__link" href={link.href}>
                        {link.label}
                      </a>
                    )}
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </nav>
      </div>

      <div className="lp-footer__bottom">
        <p className="lp-footer__copyright">© {year} Talent Recruitment Platform</p>
        <p className="lp-footer__notice">Built as a university project for educational purposes.</p>
      </div>
    </footer>
  );
}
