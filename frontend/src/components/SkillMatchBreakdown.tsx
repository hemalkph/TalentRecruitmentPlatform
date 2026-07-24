import type { SkillMatchBreakdown as SkillBreakdown } from '../types/matching';

interface Props {
  breakdown: SkillBreakdown[];
}

function SkillRow({ skill }: { skill: SkillBreakdown }) {
  const experienceGap = skill.candidateHasSkill && !skill.isExperienceRequirementMet;
  return (
    <li className={`skill-row ${skill.candidateHasSkill ? 'skill-row--matched' : 'skill-row--missing'}`}>
      <div className="skill-row__head">
        <span className="skill-row__name">{skill.skillName}</span>
        <span className="skill-tag">{skill.isRequired ? 'Required' : 'Preferred'}</span>
        <span className={`skill-tag ${skill.candidateHasSkill ? 'skill-tag--matched' : 'skill-tag--missing'}`}>
          {skill.candidateHasSkill ? 'You have this' : 'Missing'}
        </span>
      </div>
      <dl className="skill-row__meta">
        <div><dt>Your experience</dt><dd>{skill.candidateYearsExperience} yr</dd></div>
        <div><dt>Required</dt><dd>{skill.requiredYearsExperience} yr</dd></div>
        <div><dt>Experience adequacy</dt><dd>{skill.experienceAdequacyPercentage}%</dd></div>
        <div><dt>Contribution</dt><dd>{skill.contributionPercentage}%</dd></div>
      </dl>
      {experienceGap && (
        <p className="skill-row__gap">
          Experience gap: {skill.candidateYearsExperience} of {skill.requiredYearsExperience} required years.
        </p>
      )}
    </li>
  );
}

/**
 * Explainable, rule-based skill breakdown. Separates matched required, missing
 * required, and preferred skills, and surfaces experience gaps. Status is always
 * shown as visible text (not colour alone). SkillId is used only as a React key.
 */
export function SkillMatchBreakdown({ breakdown }: Props) {
  const requiredMatched = breakdown.filter((s) => s.isRequired && s.candidateHasSkill);
  const requiredMissing = breakdown.filter((s) => s.isRequired && !s.candidateHasSkill);
  const preferred = breakdown.filter((s) => !s.isRequired);

  if (breakdown.length === 0) {
    return <p className="candidate-empty">This job lists no skill requirements to match against.</p>;
  }

  return (
    <div className="skill-breakdown">
      <section className="skill-group">
        <h3 className="candidate-section-title">Matched required skills</h3>
        {requiredMatched.length === 0 ? (
          <p className="candidate-empty">None of the required skills are on your profile yet.</p>
        ) : (
          <ul className="skill-list">{requiredMatched.map((s) => <SkillRow key={s.skillId} skill={s} />)}</ul>
        )}
      </section>

      <section className="skill-group">
        <h3 className="candidate-section-title">Missing required skills</h3>
        {requiredMissing.length === 0 ? (
          <p className="candidate-empty">You meet all required skills.</p>
        ) : (
          <ul className="skill-list">{requiredMissing.map((s) => <SkillRow key={s.skillId} skill={s} />)}</ul>
        )}
      </section>

      {preferred.length > 0 && (
        <section className="skill-group">
          <h3 className="candidate-section-title">Preferred skills</h3>
          <ul className="skill-list">{preferred.map((s) => <SkillRow key={s.skillId} skill={s} />)}</ul>
        </section>
      )}
    </div>
  );
}
