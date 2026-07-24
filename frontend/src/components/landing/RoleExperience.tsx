import { useId, useRef, useState } from 'react';
import type { KeyboardEvent } from 'react';
import { useReveal } from './useReveal';
import { IconCheck } from './icons';

interface RoleTab {
  id: string;
  label: string;
  summary: string;
  capabilities: readonly string[];
}

const ROLE_TABS: readonly RoleTab[] = [
  {
    id: 'candidate',
    label: 'Candidate',
    summary: 'Discover roles and manage your applications end to end.',
    capabilities: [
      'Register, sign in and manage a candidate profile',
      'Add skills and experience',
      'Browse jobs and view full job details',
      'Submit applications and track their status history',
      'See skill-based job recommendations and match breakdowns',
      'View interviews scheduled for your applications',
    ],
  },
  {
    id: 'recruiter',
    label: 'Recruiter',
    summary: 'Run vacancies and move applicants through the process.',
    capabilities: [
      'Manage organisations and departments',
      'Create, edit and publish jobs',
      'Review applications and update their statuses',
      'Rank candidates and view matching explanations',
      'Schedule interviews',
      'View recruitment analytics',
    ],
  },
  {
    id: 'hiring-manager',
    label: 'Hiring Manager',
    summary: 'Focus on assigned interviews and structured evaluation.',
    capabilities: [
      'View assigned interviews',
      'Review candidate information for those interviews',
      'Submit structured interview evaluations',
    ],
  },
  {
    id: 'administrator',
    label: 'Administrator',
    summary: 'Oversee accounts, roles and platform activity.',
    capabilities: [
      'Manage users',
      'Activate and deactivate accounts',
      'Manage roles',
      'View platform analytics',
      'View append-only audit records',
    ],
  },
];

/**
 * Presents each role as an accessible tab set following the WAI-ARIA tabs
 * pattern: arrow keys move between tabs, Home/End jump to the ends, and each
 * panel is associated with its tab. Only genuine product capabilities appear.
 */
export function RoleExperience() {
  const [activeIndex, setActiveIndex] = useState(0);
  const baseId = useId();
  const tabRefs = useRef<(HTMLButtonElement | null)[]>([]);
  const ref = useReveal<HTMLDivElement>();

  const focusTab = (index: number) => {
    setActiveIndex(index);
    tabRefs.current[index]?.focus();
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLButtonElement>) => {
    const lastIndex = ROLE_TABS.length - 1;
    switch (event.key) {
      case 'ArrowRight':
      case 'ArrowDown':
        event.preventDefault();
        focusTab(activeIndex === lastIndex ? 0 : activeIndex + 1);
        break;
      case 'ArrowLeft':
      case 'ArrowUp':
        event.preventDefault();
        focusTab(activeIndex === 0 ? lastIndex : activeIndex - 1);
        break;
      case 'Home':
        event.preventDefault();
        focusTab(0);
        break;
      case 'End':
        event.preventDefault();
        focusTab(lastIndex);
        break;
      default:
        break;
    }
  };

  return (
    <section className="lp-section lp-roles" id="roles" aria-labelledby="lp-roles-heading">
      <div className="lp-section__head">
        <h2 className="lp-section__title" id="lp-roles-heading">
          Built around what each role needs
        </h2>
        <p className="lp-section__lead">
          Select a role to see the capabilities available to it.
        </p>
      </div>

      <div className="lp-tabs lp-reveal" ref={ref}>
        <div className="lp-tabs__list" role="tablist" aria-label="Platform roles">
          {ROLE_TABS.map((tab, index) => {
            const selected = index === activeIndex;
            return (
              <button
                key={tab.id}
                type="button"
                role="tab"
                id={`${baseId}-tab-${tab.id}`}
                aria-selected={selected}
                aria-controls={`${baseId}-panel-${tab.id}`}
                tabIndex={selected ? 0 : -1}
                className={`lp-tabs__tab${selected ? ' lp-tabs__tab--active' : ''}`}
                ref={(node) => {
                  tabRefs.current[index] = node;
                }}
                onClick={() => setActiveIndex(index)}
                onKeyDown={handleKeyDown}
              >
                {tab.label}
              </button>
            );
          })}
        </div>

        {ROLE_TABS.map((tab, index) => (
          <div
            key={tab.id}
            role="tabpanel"
            id={`${baseId}-panel-${tab.id}`}
            aria-labelledby={`${baseId}-tab-${tab.id}`}
            hidden={index !== activeIndex}
            className="lp-tabs__panel"
            tabIndex={0}
          >
            <p className="lp-tabs__summary">{tab.summary}</p>
            <ul className="lp-feature-list lp-feature-list--two-col">
              {tab.capabilities.map((capability) => (
                <li className="lp-feature-list__item" key={capability}>
                  <span className="lp-feature-list__mark" aria-hidden="true">
                    <IconCheck />
                  </span>
                  <span className="lp-feature-list__text lp-feature-list__text--single">
                    {capability}
                  </span>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </div>
    </section>
  );
}
