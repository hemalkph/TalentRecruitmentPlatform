import type { ComponentType, SVGProps } from 'react';
import { useReveal } from './useReveal';
import { IconChart, IconCheck, IconEye, IconLayers, IconLock, IconShield } from './icons';

interface SecurityItem {
  title: string;
  description: string;
  Icon: ComponentType<SVGProps<SVGSVGElement>>;
}

const SECURITY_ITEMS: readonly SecurityItem[] = [
  { title: 'Secure account access', description: 'Every account signs in through authenticated access.', Icon: IconLock },
  { title: 'Role-based permissions', description: 'People only reach the areas their role allows.', Icon: IconShield },
  { title: 'Protected candidate information', description: 'Candidate data is only shown to permitted roles.', Icon: IconEye },
  { title: 'Controlled recruitment actions', description: 'Recruitment actions are limited to the right roles.', Icon: IconLayers },
  { title: 'Transparent matching results', description: 'Match results always show how they were reached.', Icon: IconCheck },
  { title: 'Recorded administrative activity', description: 'Administrative actions are kept in append-only records.', Icon: IconChart },
];

/**
 * Trust section covering genuine platform safeguards. No compliance
 * certifications are claimed.
 */
export function SecuritySection() {
  const ref = useReveal<HTMLDivElement>();

  return (
    <section className="lp-section lp-security" id="security" aria-labelledby="lp-security-heading">
      <div className="lp-section__head">
        <p className="lp-eyebrow">Security and responsible recruitment</p>
        <h2 className="lp-section__title" id="lp-security-heading">
          Careful access, transparent decisions
        </h2>
        <p className="lp-section__lead">
          The platform is built so the right people see the right information, and so recruitment
          decisions stay accountable.
        </p>
      </div>

      <div className="lp-security__grid lp-reveal" ref={ref}>
        {SECURITY_ITEMS.map((item) => (
          <article className="lp-security__card" key={item.title}>
            <span className="lp-security__icon" aria-hidden="true">
              <item.Icon />
            </span>
            <h3 className="lp-security__card-title">{item.title}</h3>
            <p className="lp-security__card-text">{item.description}</p>
          </article>
        ))}
      </div>
    </section>
  );
}
