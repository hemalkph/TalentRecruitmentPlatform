import type { ComponentType, SVGProps } from 'react';
import { useReveal } from './useReveal';
import { IconBriefcase, IconClipboard, IconShield, IconUser } from './icons';

interface RoleNode {
  role: string;
  summary: string;
  Icon: ComponentType<SVGProps<SVGSVGElement>>;
}

const ROLE_NODES: readonly RoleNode[] = [
  { role: 'Candidates', summary: 'Build a profile, discover roles and track every application.', Icon: IconUser },
  { role: 'Recruiters', summary: 'Publish jobs, review applicants and move them through stages.', Icon: IconBriefcase },
  { role: 'Hiring Managers', summary: 'Review assigned interviews and submit structured evaluations.', Icon: IconClipboard },
  { role: 'Administrators', summary: 'Manage users and roles, and oversee platform activity.', Icon: IconShield },
];

/**
 * Explains how the four roles connect around a single recruitment workflow.
 * A full-width connected row on larger screens; a vertical stack on mobile.
 */
export function PlatformSummary() {
  const ref = useReveal<HTMLDivElement>();

  return (
    <section className="lp-section lp-platform" id="platform" aria-labelledby="lp-platform-heading">
      <div className="lp-section__head">
        <h2 className="lp-section__title" id="lp-platform-heading">
          One workflow, four connected roles
        </h2>
        <p className="lp-section__lead">
          Everyone works from the same jobs, applications and interviews — so information stays
          consistent from a candidate&apos;s first application to a hiring team&apos;s final decision.
        </p>
      </div>

      <div className="lp-role-flow lp-reveal" ref={ref}>
        {ROLE_NODES.map((node) => (
          <article className="lp-role-node" key={node.role}>
            <span className="lp-role-node__icon" aria-hidden="true">
              <node.Icon />
            </span>
            <h3 className="lp-role-node__title">{node.role}</h3>
            <p className="lp-role-node__text">{node.summary}</p>
          </article>
        ))}
      </div>
    </section>
  );
}
