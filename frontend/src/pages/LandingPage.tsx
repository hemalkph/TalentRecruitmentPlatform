import { LandingHeader } from '../components/landing/LandingHeader';
import { LandingHero } from '../components/landing/LandingHero';
import { PlatformSummary } from '../components/landing/PlatformSummary';
import { CandidateExperience } from '../components/landing/CandidateExperience';
import { EmployerExperience } from '../components/landing/EmployerExperience';
import { MatchingExplanation } from '../components/landing/MatchingExplanation';
import { RecruitmentJourney } from '../components/landing/RecruitmentJourney';
import { RoleExperience } from '../components/landing/RoleExperience';
import { SecuritySection } from '../components/landing/SecuritySection';
import { LandingCallToAction } from '../components/landing/LandingCallToAction';
import { LandingFooter } from '../components/landing/LandingFooter';
import '../styles/landing.css';

/**
 * Public landing page for the Talent Recruitment Platform. Composes the public
 * header, the marketing sections and the footer. All calls to action are
 * authentication-aware and no protected data is loaded here.
 */
export function LandingPage() {
  return (
    <div className="lp-root" id="top">
      <a className="lp-skip-link" href="#main-content">
        Skip to main content
      </a>
      <LandingHeader />
      <main>
        <LandingHero />
        <PlatformSummary />
        <CandidateExperience />
        <EmployerExperience />
        <MatchingExplanation />
        <RecruitmentJourney />
        <RoleExperience />
        <SecuritySection />
        <LandingCallToAction />
      </main>
      <LandingFooter />
    </div>
  );
}
