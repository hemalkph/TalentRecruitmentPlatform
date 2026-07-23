import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { organizationService } from '../services/organizationService';
import { ApiError } from '../services/apiClient';
import { EDUCATION_LEVELS, PROFICIENCY_LEVELS } from '../types/candidate';
import type { EducationLevel, SkillProficiencyLevel } from '../types/candidate';
import {
  EMPLOYMENT_TYPES,
  EMPLOYMENT_TYPE_LABELS,
  WORKPLACE_TYPES,
  WORKPLACE_TYPE_LABELS,
} from '../types/job';
import type {
  CreateJobRequest,
  EmploymentType,
  RecruiterJobResponse,
  WorkplaceType,
} from '../types/job';
import type { Department, Organization } from '../types/organization';

interface SkillRow {
  skillName: string;
  minimumProficiencyLevel: SkillProficiencyLevel;
  minimumYearsExperience: string;
  isRequired: boolean;
}

interface JobFormProps {
  organizations: Organization[];
  initialJob: RecruiterJobResponse | null;
  submitting: boolean;
  formError: string;
  submitLabel: string;
  onSubmit: (payload: CreateJobRequest) => void | Promise<void>;
}

const EMPTY_SKILL: SkillRow = {
  skillName: '',
  minimumProficiencyLevel: 'Beginner',
  minimumYearsExperience: '0',
  isRequired: true,
};

/** Converts an ISO (UTC) instant to a value a datetime-local input accepts. */
function toLocalInput(iso: string | null): string {
  if (!iso) return '';
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

/** Converts a datetime-local value to an ISO (UTC) instant, or null when empty. */
function toIsoOrNull(local: string): string | null {
  if (!local) return null;
  const date = new Date(local);
  return Number.isNaN(date.getTime()) ? null : date.toISOString();
}

function isWholeNumberInRange(value: string, min: number, max: number): boolean {
  const n = Number(value);
  return Number.isInteger(n) && n >= min && n <= max;
}

export function JobForm({
  organizations,
  initialJob,
  submitting,
  formError,
  submitLabel,
  onSubmit,
}: JobFormProps) {
  const [organizationId, setOrganizationId] = useState(initialJob?.organizationId ?? '');
  const [departmentId, setDepartmentId] = useState(initialJob?.departmentId ?? '');
  const [departments, setDepartments] = useState<Department[]>([]);
  const [departmentsError, setDepartmentsError] = useState('');

  const [title, setTitle] = useState(initialJob?.title ?? '');
  const [description, setDescription] = useState(initialJob?.description ?? '');
  const [responsibilities, setResponsibilities] = useState(initialJob?.responsibilities ?? '');
  const [location, setLocation] = useState(initialJob?.location ?? '');
  const [employmentType, setEmploymentType] = useState<EmploymentType>(
    initialJob?.employmentType ?? 'FullTime',
  );
  const [workplaceType, setWorkplaceType] = useState<WorkplaceType>(
    initialJob?.workplaceType ?? 'OnSite',
  );
  const [minimumYearsExperience, setMinimumYearsExperience] = useState(
    String(initialJob?.minimumYearsExperience ?? 0),
  );
  const [minimumEducationLevel, setMinimumEducationLevel] = useState<EducationLevel>(
    initialJob?.minimumEducationLevel ?? 'Bachelors',
  );
  const [salaryMinimum, setSalaryMinimum] = useState(
    initialJob?.salaryMinimum != null ? String(initialJob.salaryMinimum) : '',
  );
  const [salaryMaximum, setSalaryMaximum] = useState(
    initialJob?.salaryMaximum != null ? String(initialJob.salaryMaximum) : '',
  );
  const [currency, setCurrency] = useState(initialJob?.currency ?? '');
  const [deadline, setDeadline] = useState(toLocalInput(initialJob?.applicationDeadlineUtc ?? null));
  const [skills, setSkills] = useState<SkillRow[]>(
    initialJob?.requiredSkills.map((s) => ({
      skillName: s.skillName,
      minimumProficiencyLevel: s.minimumProficiencyLevel,
      minimumYearsExperience: String(s.minimumYearsExperience),
      isRequired: s.isRequired,
    })) ?? [],
  );

  const [errors, setErrors] = useState<Record<string, string>>({});

  // Load departments whenever the selected organization changes.
  useEffect(() => {
    if (!organizationId) {
      setDepartments([]);
      return;
    }
    let active = true;
    setDepartmentsError('');
    (async () => {
      try {
        const list = await organizationService.listDepartments(organizationId);
        if (active) setDepartments(list);
      } catch (error) {
        if (active) {
          setDepartments([]);
          setDepartmentsError(
            error instanceof ApiError ? error.message : 'Failed to load departments.',
          );
        }
      }
    })();
    return () => {
      active = false;
    };
  }, [organizationId]);

  const updateSkill = (index: number, patch: Partial<SkillRow>) => {
    setSkills((current) => current.map((row, i) => (i === index ? { ...row, ...patch } : row)));
  };

  const addSkill = () => setSkills((current) => [...current, { ...EMPTY_SKILL }]);

  const removeSkill = (index: number) =>
    setSkills((current) => current.filter((_, i) => i !== index));

  const validate = (): boolean => {
    const next: Record<string, string> = {};
    if (!organizationId) next.organizationId = 'Organization is required.';
    if (!departmentId) next.departmentId = 'Department is required.';
    if (!title.trim()) next.title = 'Title is required.';
    else if (title.length > 200) next.title = 'Title must be 200 characters or fewer.';
    if (!description.trim()) next.description = 'Description is required.';
    else if (description.length > 5000) next.description = 'Description must be 5000 characters or fewer.';
    if (responsibilities.length > 5000) next.responsibilities = 'Responsibilities must be 5000 characters or fewer.';
    if (location.length > 200) next.location = 'Location must be 200 characters or fewer.';
    if (!isWholeNumberInRange(minimumYearsExperience, 0, 60)) {
      next.minimumYearsExperience = 'Experience must be a whole number between 0 and 60.';
    }

    const min = salaryMinimum.trim() === '' ? null : Number(salaryMinimum);
    const max = salaryMaximum.trim() === '' ? null : Number(salaryMaximum);
    if (min !== null && (Number.isNaN(min) || min < 0)) next.salaryMinimum = 'Salary minimum cannot be negative.';
    if (max !== null && (Number.isNaN(max) || max < 0)) next.salaryMaximum = 'Salary maximum cannot be negative.';
    if (min !== null && max !== null && !Number.isNaN(min) && !Number.isNaN(max) && max < min) {
      next.salaryMaximum = 'Salary maximum cannot be lower than salary minimum.';
    }

    if (currency.trim() !== '' && !/^[A-Za-z]{3}$/.test(currency.trim())) {
      next.currency = 'Currency must be a 3-letter code (e.g. USD).';
    }

    const seen = new Set<string>();
    skills.forEach((row, index) => {
      if (!row.skillName.trim()) next[`skill-${index}`] = 'Skill name is required.';
      else if (!isWholeNumberInRange(row.minimumYearsExperience, 0, 60)) {
        next[`skill-${index}`] = 'Skill experience must be a whole number between 0 and 60.';
      }
      const key = row.skillName.trim().toUpperCase().replace(/\s+/g, ' ');
      if (key && seen.has(key)) next[`skill-${index}`] = 'This skill is listed more than once.';
      if (key) seen.add(key);
    });

    setErrors(next);
    return Object.keys(next).length === 0;
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (!validate()) return;

    const payload: CreateJobRequest = {
      organizationId,
      departmentId,
      title: title.trim(),
      description: description.trim(),
      responsibilities: responsibilities.trim(),
      location: location.trim(),
      employmentType,
      workplaceType,
      minimumYearsExperience: Number(minimumYearsExperience),
      minimumEducationLevel,
      salaryMinimum: salaryMinimum.trim() === '' ? null : Number(salaryMinimum),
      salaryMaximum: salaryMaximum.trim() === '' ? null : Number(salaryMaximum),
      currency: currency.trim() === '' ? null : currency.trim().toUpperCase(),
      applicationDeadlineUtc: toIsoOrNull(deadline),
      requiredSkills: skills.map((row) => ({
        skillName: row.skillName.trim(),
        minimumProficiencyLevel: row.minimumProficiencyLevel,
        minimumYearsExperience: Number(row.minimumYearsExperience),
        isRequired: row.isRequired,
      })),
    };

    await onSubmit(payload);
  };

  return (
    <form className="auth-form job-form" onSubmit={handleSubmit} noValidate>
      {formError && <p className="auth-alert" role="alert">{formError}</p>}

      <div className="candidate-grid">
        <label className="auth-field">
          <span>Organization</span>
          <select
            value={organizationId}
            onChange={(e) => {
              setOrganizationId(e.target.value);
              setDepartmentId('');
            }}
            disabled={submitting}
          >
            <option value="">Select an organization…</option>
            {organizations.map((org) => (
              <option key={org.id} value={org.id}>{org.name}</option>
            ))}
          </select>
          {errors.organizationId && <span className="auth-field__error">{errors.organizationId}</span>}
        </label>

        <label className="auth-field">
          <span>Department</span>
          <select
            value={departmentId}
            onChange={(e) => setDepartmentId(e.target.value)}
            disabled={submitting || !organizationId}
          >
            <option value="">
              {organizationId ? 'Select a department…' : 'Select an organization first'}
            </option>
            {departments.map((dept) => (
              <option key={dept.id} value={dept.id}>{dept.name}</option>
            ))}
          </select>
          {errors.departmentId && <span className="auth-field__error">{errors.departmentId}</span>}
          {departmentsError && <span className="auth-field__error">{departmentsError}</span>}
        </label>
      </div>

      <label className="auth-field">
        <span>Title</span>
        <input
          type="text"
          value={title}
          maxLength={200}
          onChange={(e) => setTitle(e.target.value)}
          disabled={submitting}
        />
        {errors.title && <span className="auth-field__error">{errors.title}</span>}
      </label>

      <label className="auth-field">
        <span>Description</span>
        <textarea
          rows={5}
          value={description}
          maxLength={5000}
          onChange={(e) => setDescription(e.target.value)}
          disabled={submitting}
        />
        {errors.description && <span className="auth-field__error">{errors.description}</span>}
      </label>

      <label className="auth-field">
        <span>Responsibilities</span>
        <textarea
          rows={4}
          value={responsibilities}
          maxLength={5000}
          onChange={(e) => setResponsibilities(e.target.value)}
          disabled={submitting}
        />
        {errors.responsibilities && <span className="auth-field__error">{errors.responsibilities}</span>}
      </label>

      <div className="candidate-grid">
        <label className="auth-field">
          <span>Location</span>
          <input
            type="text"
            value={location}
            maxLength={200}
            onChange={(e) => setLocation(e.target.value)}
            disabled={submitting}
          />
          {errors.location && <span className="auth-field__error">{errors.location}</span>}
        </label>

        <label className="auth-field">
          <span>Employment type</span>
          <select
            value={employmentType}
            onChange={(e) => setEmploymentType(e.target.value as EmploymentType)}
            disabled={submitting}
          >
            {EMPLOYMENT_TYPES.map((t) => (
              <option key={t} value={t}>{EMPLOYMENT_TYPE_LABELS[t]}</option>
            ))}
          </select>
        </label>

        <label className="auth-field">
          <span>Workplace type</span>
          <select
            value={workplaceType}
            onChange={(e) => setWorkplaceType(e.target.value as WorkplaceType)}
            disabled={submitting}
          >
            {WORKPLACE_TYPES.map((t) => (
              <option key={t} value={t}>{WORKPLACE_TYPE_LABELS[t]}</option>
            ))}
          </select>
        </label>

        <label className="auth-field">
          <span>Minimum experience (years)</span>
          <input
            type="number"
            min={0}
            max={60}
            value={minimumYearsExperience}
            onChange={(e) => setMinimumYearsExperience(e.target.value)}
            disabled={submitting}
          />
          {errors.minimumYearsExperience && (
            <span className="auth-field__error">{errors.minimumYearsExperience}</span>
          )}
        </label>

        <label className="auth-field">
          <span>Minimum education</span>
          <select
            value={minimumEducationLevel}
            onChange={(e) => setMinimumEducationLevel(e.target.value as EducationLevel)}
            disabled={submitting}
          >
            {EDUCATION_LEVELS.map((level) => (
              <option key={level} value={level}>{level}</option>
            ))}
          </select>
        </label>

        <label className="auth-field">
          <span>Currency (3-letter)</span>
          <input
            type="text"
            value={currency}
            maxLength={3}
            placeholder="USD"
            onChange={(e) => setCurrency(e.target.value)}
            disabled={submitting}
          />
          {errors.currency && <span className="auth-field__error">{errors.currency}</span>}
        </label>

        <label className="auth-field">
          <span>Salary minimum</span>
          <input
            type="number"
            min={0}
            value={salaryMinimum}
            onChange={(e) => setSalaryMinimum(e.target.value)}
            disabled={submitting}
          />
          {errors.salaryMinimum && <span className="auth-field__error">{errors.salaryMinimum}</span>}
        </label>

        <label className="auth-field">
          <span>Salary maximum</span>
          <input
            type="number"
            min={0}
            value={salaryMaximum}
            onChange={(e) => setSalaryMaximum(e.target.value)}
            disabled={submitting}
          />
          {errors.salaryMaximum && <span className="auth-field__error">{errors.salaryMaximum}</span>}
        </label>

        <label className="auth-field">
          <span>Application deadline</span>
          <input
            type="datetime-local"
            value={deadline}
            onChange={(e) => setDeadline(e.target.value)}
            disabled={submitting}
          />
        </label>
      </div>

      <section className="job-skills-editor">
        <div className="job-skills-editor__header">
          <h2 className="candidate-section-title">Required skills</h2>
          <button type="button" className="auth-button auth-button--ghost" onClick={addSkill} disabled={submitting}>
            Add skill
          </button>
        </div>
        <p className="candidate-empty">
          At least one required skill is needed before a job can be published.
        </p>

        {skills.length === 0 ? (
          <p className="candidate-empty">No skills added yet.</p>
        ) : (
          <ul className="job-skill-rows">
            {skills.map((row, index) => (
              // Row order is stable within a single edit session; index key is acceptable here.
              <li key={index} className="job-skill-row">
                <div className="job-skill-row__fields">
                  <label className="auth-field">
                    <span>Skill name</span>
                    <input
                      type="text"
                      value={row.skillName}
                      maxLength={100}
                      onChange={(e) => updateSkill(index, { skillName: e.target.value })}
                      disabled={submitting}
                    />
                  </label>
                  <label className="auth-field">
                    <span>Min. proficiency</span>
                    <select
                      value={row.minimumProficiencyLevel}
                      onChange={(e) =>
                        updateSkill(index, { minimumProficiencyLevel: e.target.value as SkillProficiencyLevel })
                      }
                      disabled={submitting}
                    >
                      {PROFICIENCY_LEVELS.map((level) => (
                        <option key={level} value={level}>{level}</option>
                      ))}
                    </select>
                  </label>
                  <label className="auth-field">
                    <span>Min. years</span>
                    <input
                      type="number"
                      min={0}
                      max={60}
                      value={row.minimumYearsExperience}
                      onChange={(e) => updateSkill(index, { minimumYearsExperience: e.target.value })}
                      disabled={submitting}
                    />
                  </label>
                  <label className="auth-field job-skill-row__toggle">
                    <span>Required</span>
                    <input
                      type="checkbox"
                      checked={row.isRequired}
                      onChange={(e) => updateSkill(index, { isRequired: e.target.checked })}
                      disabled={submitting}
                    />
                  </label>
                </div>
                <button
                  type="button"
                  className="auth-button auth-button--ghost"
                  onClick={() => removeSkill(index)}
                  disabled={submitting}
                >
                  Remove
                </button>
                {errors[`skill-${index}`] && (
                  <span className="auth-field__error">{errors[`skill-${index}`]}</span>
                )}
              </li>
            ))}
          </ul>
        )}
      </section>

      <button type="submit" className="auth-button" disabled={submitting}>
        {submitting ? 'Saving…' : submitLabel}
      </button>
    </form>
  );
}
