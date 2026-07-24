import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { candidateService } from '../services/candidateService';
import { ApiError } from '../services/apiClient';
import {
  EDUCATION_LEVELS,
  PROFICIENCY_LEVELS,
  type CandidateSkillResponse,
  type EducationLevel,
  type SkillProficiencyLevel,
} from '../types/candidate';

interface ProfileForm {
  headline: string;
  professionalSummary: string;
  phoneNumber: string;
  location: string;
  yearsOfExperience: string;
  educationLevel: EducationLevel;
}

const EMPTY_PROFILE: ProfileForm = {
  headline: '',
  professionalSummary: '',
  phoneNumber: '',
  location: '',
  yearsOfExperience: '0',
  educationLevel: 'Bachelors',
};

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof ApiError ? error.message : fallback;
}

export function CandidateProfilePage() {
  const [loading, setLoading] = useState(true);
  const [hasProfile, setHasProfile] = useState(false);
  const [form, setForm] = useState<ProfileForm>(EMPTY_PROFILE);
  const [profileErrors, setProfileErrors] = useState<Record<string, string>>({});
  const [profileError, setProfileError] = useState('');
  const [profileSuccess, setProfileSuccess] = useState('');
  const [savingProfile, setSavingProfile] = useState(false);

  const [skills, setSkills] = useState<CandidateSkillResponse[]>([]);
  const [skillName, setSkillName] = useState('');
  const [skillLevel, setSkillLevel] = useState<SkillProficiencyLevel>('Beginner');
  const [skillYears, setSkillYears] = useState('0');
  const [skillErrors, setSkillErrors] = useState<Record<string, string>>({});
  const [skillError, setSkillError] = useState('');
  const [addingSkill, setAddingSkill] = useState(false);

  const [editingSkillId, setEditingSkillId] = useState<string | null>(null);
  const [editLevel, setEditLevel] = useState<SkillProficiencyLevel>('Beginner');
  const [editYears, setEditYears] = useState('0');
  const [editError, setEditError] = useState('');

  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const profile = await candidateService.getMyProfile();
        if (!active) return;
        setForm({
          headline: profile.headline,
          professionalSummary: profile.professionalSummary,
          phoneNumber: profile.phoneNumber,
          location: profile.location,
          yearsOfExperience: String(profile.yearsOfExperience),
          educationLevel: profile.educationLevel,
        });
        setSkills(profile.skills);
        setHasProfile(true);
      } catch (error) {
        if (!active) return;
        if (error instanceof ApiError && error.status === 404) {
          setHasProfile(false); // No profile yet — show the empty state.
        } else {
          setProfileError(errorMessage(error, 'Failed to load your profile.'));
        }
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => {
      active = false;
    };
  }, []);

  const validYears = (value: string): boolean => {
    const n = Number(value);
    return Number.isInteger(n) && n >= 0 && n <= 60;
  };

  const submitProfile = async (event: FormEvent) => {
    event.preventDefault();
    setProfileError('');
    setProfileSuccess('');

    const errors: Record<string, string> = {};
    if (!form.headline.trim()) errors.headline = 'Headline is required.';
    if (form.headline.length > 150) errors.headline = 'Headline must be 150 characters or fewer.';
    if (!validYears(form.yearsOfExperience)) {
      errors.yearsOfExperience = 'Years of experience must be a whole number between 0 and 60.';
    }
    setProfileErrors(errors);
    if (Object.keys(errors).length > 0) return;

    setSavingProfile(true);
    try {
      const saved = await candidateService.upsertMyProfile({
        headline: form.headline.trim(),
        professionalSummary: form.professionalSummary.trim(),
        phoneNumber: form.phoneNumber.trim(),
        location: form.location.trim(),
        yearsOfExperience: Number(form.yearsOfExperience),
        educationLevel: form.educationLevel,
      });
      setSkills(saved.skills);
      setHasProfile(true);
      setProfileSuccess('Profile saved.');
    } catch (error) {
      setProfileError(errorMessage(error, 'Failed to save your profile.'));
    } finally {
      setSavingProfile(false);
    }
  };

  const submitSkill = async (event: FormEvent) => {
    event.preventDefault();
    setSkillError('');

    const errors: Record<string, string> = {};
    if (!skillName.trim()) errors.skillName = 'Skill name is required.';
    if (!validYears(skillYears)) errors.skillYears = 'Years must be a whole number between 0 and 60.';
    setSkillErrors(errors);
    if (Object.keys(errors).length > 0) return;

    setAddingSkill(true);
    try {
      const added = await candidateService.addSkill({
        skillName: skillName.trim(),
        proficiencyLevel: skillLevel,
        yearsOfExperience: Number(skillYears),
      });
      setSkills((current) => [...current, added]);
      setSkillName('');
      setSkillLevel('Beginner');
      setSkillYears('0');
    } catch (error) {
      if (error instanceof ApiError && error.status === 409) {
        setSkillError('You have already added this skill.');
      } else if (error instanceof ApiError && error.status === 404) {
        setSkillError('Save your profile before adding skills.');
      } else {
        setSkillError(errorMessage(error, 'Failed to add the skill.'));
      }
    } finally {
      setAddingSkill(false);
    }
  };

  const startEdit = (skill: CandidateSkillResponse) => {
    setEditError('');
    setEditingSkillId(skill.skillId);
    setEditLevel(skill.proficiencyLevel);
    setEditYears(String(skill.yearsOfExperience));
  };

  const saveEdit = async (skillId: string) => {
    setEditError('');
    if (!validYears(editYears)) {
      setEditError('Years must be a whole number between 0 and 60.');
      return;
    }
    try {
      const updated = await candidateService.updateSkill(skillId, {
        proficiencyLevel: editLevel,
        yearsOfExperience: Number(editYears),
      });
      setSkills((current) => current.map((s) => (s.skillId === skillId ? updated : s)));
      setEditingSkillId(null);
    } catch (error) {
      setEditError(errorMessage(error, 'Failed to update the skill.'));
    }
  };

  const removeSkill = async (skill: CandidateSkillResponse) => {
    if (!window.confirm(`Remove "${skill.skillName}" from your profile?`)) return;
    try {
      await candidateService.removeSkill(skill.skillId);
      setSkills((current) => current.filter((s) => s.skillId !== skill.skillId));
    } catch (error) {
      setSkillError(errorMessage(error, 'Failed to remove the skill.'));
    }
  };

  if (loading) {
    return <div className="auth-status-screen">Loading your profile…</div>;
  }

  return (
    <main className="candidate-page">
      <div className="candidate-container">
        <header className="candidate-topbar">
          <div>
            <p className="auth-eyebrow">Talent Recruitment Platform</p>
            <h1 className="dashboard-title">Candidate Profile</h1>
          </div>
          <Link className="auth-button auth-button--ghost" to="/dashboard">
            Back to dashboard
          </Link>
        </header>

        {!hasProfile && (
          <p className="candidate-empty">
            You don't have a profile yet. Fill in the details below and save to create one.
          </p>
        )}

        {/* Profile section */}
        <section className="candidate-card">
          <h2 className="candidate-section-title">Professional profile</h2>
          <form className="auth-form" onSubmit={submitProfile} noValidate>
            {profileError && <p className="auth-alert" role="alert">{profileError}</p>}
            {profileSuccess && <p className="candidate-success" role="status">{profileSuccess}</p>}

            <label className="auth-field">
              <span>Headline</span>
              <input
                type="text"
                value={form.headline}
                maxLength={150}
                onChange={(e) => setForm({ ...form, headline: e.target.value })}
                disabled={savingProfile}
              />
              {profileErrors.headline && <span className="auth-field__error">{profileErrors.headline}</span>}
            </label>

            <label className="auth-field">
              <span>Professional summary</span>
              <textarea
                rows={4}
                value={form.professionalSummary}
                maxLength={2000}
                onChange={(e) => setForm({ ...form, professionalSummary: e.target.value })}
                disabled={savingProfile}
              />
            </label>

            <div className="candidate-grid">
              <label className="auth-field">
                <span>Phone number</span>
                <input
                  type="tel"
                  value={form.phoneNumber}
                  maxLength={30}
                  onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })}
                  disabled={savingProfile}
                />
              </label>

              <label className="auth-field">
                <span>Location</span>
                <input
                  type="text"
                  value={form.location}
                  maxLength={150}
                  onChange={(e) => setForm({ ...form, location: e.target.value })}
                  disabled={savingProfile}
                />
              </label>

              <label className="auth-field">
                <span>Years of experience</span>
                <input
                  type="number"
                  min={0}
                  max={60}
                  value={form.yearsOfExperience}
                  onChange={(e) => setForm({ ...form, yearsOfExperience: e.target.value })}
                  disabled={savingProfile}
                />
                {profileErrors.yearsOfExperience && (
                  <span className="auth-field__error">{profileErrors.yearsOfExperience}</span>
                )}
              </label>

              <label className="auth-field">
                <span>Education level</span>
                <select
                  value={form.educationLevel}
                  onChange={(e) => setForm({ ...form, educationLevel: e.target.value as EducationLevel })}
                  disabled={savingProfile}
                >
                  {EDUCATION_LEVELS.map((level) => (
                    <option key={level} value={level}>{level}</option>
                  ))}
                </select>
              </label>
            </div>

            <button type="submit" className="auth-button" disabled={savingProfile}>
              {savingProfile ? 'Saving…' : 'Save profile'}
            </button>
          </form>
        </section>

        {/* Skills section */}
        <section className="candidate-card">
          <h2 className="candidate-section-title">Skills</h2>

          {!hasProfile ? (
            <p className="candidate-empty">Save your profile first to start adding skills.</p>
          ) : (
            <>
              <form className="candidate-skill-form" onSubmit={submitSkill} noValidate>
                {skillError && <p className="auth-alert" role="alert">{skillError}</p>}
                <div className="candidate-grid">
                  <label className="auth-field">
                    <span>Skill name</span>
                    <input
                      type="text"
                      value={skillName}
                      maxLength={100}
                      onChange={(e) => setSkillName(e.target.value)}
                      disabled={addingSkill}
                    />
                    {skillErrors.skillName && <span className="auth-field__error">{skillErrors.skillName}</span>}
                  </label>

                  <label className="auth-field">
                    <span>Proficiency</span>
                    <select
                      value={skillLevel}
                      onChange={(e) => setSkillLevel(e.target.value as SkillProficiencyLevel)}
                      disabled={addingSkill}
                    >
                      {PROFICIENCY_LEVELS.map((level) => (
                        <option key={level} value={level}>{level}</option>
                      ))}
                    </select>
                  </label>

                  <label className="auth-field">
                    <span>Years</span>
                    <input
                      type="number"
                      min={0}
                      max={60}
                      value={skillYears}
                      onChange={(e) => setSkillYears(e.target.value)}
                      disabled={addingSkill}
                    />
                    {skillErrors.skillYears && <span className="auth-field__error">{skillErrors.skillYears}</span>}
                  </label>
                </div>
                <button type="submit" className="auth-button" disabled={addingSkill}>
                  {addingSkill ? 'Adding…' : 'Add skill'}
                </button>
              </form>

              {skills.length === 0 ? (
                <p className="candidate-empty">No skills added yet.</p>
              ) : (
                <ul className="candidate-skill-list">
                  {skills.map((skill) => (
                    <li key={skill.skillId} className="candidate-skill">
                      {editingSkillId === skill.skillId ? (
                        <div className="candidate-skill__edit">
                          <strong>{skill.skillName}</strong>
                          <select
                            value={editLevel}
                            onChange={(e) => setEditLevel(e.target.value as SkillProficiencyLevel)}
                          >
                            {PROFICIENCY_LEVELS.map((level) => (
                              <option key={level} value={level}>{level}</option>
                            ))}
                          </select>
                          <input
                            type="number"
                            min={0}
                            max={60}
                            value={editYears}
                            onChange={(e) => setEditYears(e.target.value)}
                          />
                          <button type="button" className="auth-button" onClick={() => saveEdit(skill.skillId)}>
                            Save
                          </button>
                          <button
                            type="button"
                            className="auth-button auth-button--ghost"
                            onClick={() => setEditingSkillId(null)}
                          >
                            Cancel
                          </button>
                          {editError && <span className="auth-field__error">{editError}</span>}
                        </div>
                      ) : (
                        <div className="candidate-skill__view">
                          <div>
                            <strong>{skill.skillName}</strong>
                            <span className="candidate-skill__meta">
                              {skill.proficiencyLevel} · {skill.yearsOfExperience} yr
                            </span>
                          </div>
                          <div className="candidate-skill__actions">
                            <button
                              type="button"
                              className="auth-button auth-button--ghost"
                              onClick={() => startEdit(skill)}
                            >
                              Edit
                            </button>
                            <button
                              type="button"
                              className="auth-button auth-button--ghost"
                              onClick={() => removeSkill(skill)}
                            >
                              Remove
                            </button>
                          </div>
                        </div>
                      )}
                    </li>
                  ))}
                </ul>
              )}
            </>
          )}
        </section>
      </div>
    </main>
  );
}
