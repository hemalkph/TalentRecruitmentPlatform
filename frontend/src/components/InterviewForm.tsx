import { useMemo, useState } from 'react';
import {
  INTERVIEW_MODES,
  INTERVIEW_MODE_LABELS,
} from '../types/interview';
import type { HiringManagerSummary, InterviewMode } from '../types/interview';

export interface InterviewFormValues {
  roundNumber: number;
  title: string;
  interviewerUserId: string;
  mode: InterviewMode;
  scheduledStartUtc: string;
  scheduledEndUtc: string;
  location: string | null;
  meetingLink: string | null;
  notes: string | null;
}

interface InterviewFormProps {
  mode: 'create' | 'edit';
  hiringManagers: HiringManagerSummary[];
  submitting: boolean;
  submitLabel: string;
  serverError?: string;
  initial?: Partial<InterviewFormValues>;
  onSubmit: (values: InterviewFormValues) => void;
  onCancel?: () => void;
}

/** UTC ISO instant → value for a <input type="datetime-local"> (local wall clock). */
function toLocalInput(iso: string | undefined): string {
  if (!iso) return '';
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return '';
  const offsetMs = date.getTimezoneOffset() * 60000;
  return new Date(date.getTime() - offsetMs).toISOString().slice(0, 16);
}

/** datetime-local value (local) → UTC ISO instant for the API. */
function toUtcIso(local: string): string {
  return new Date(local).toISOString();
}

/**
 * Shared scheduling/editing form for an interview. Enforces the same client-side
 * rules the backend validates (future start, end after start, meeting link for
 * Online, location for InPerson) but the backend remains authoritative — server
 * validation/conflict messages are surfaced via `serverError`. The round number is
 * editable only when scheduling (fixed on edit). No actor ids are collected here.
 */
export function InterviewForm({
  mode,
  hiringManagers,
  submitting,
  submitLabel,
  serverError,
  initial,
  onSubmit,
  onCancel,
}: InterviewFormProps) {
  const [roundNumber, setRoundNumber] = useState(initial?.roundNumber ?? 1);
  const [title, setTitle] = useState(initial?.title ?? '');
  const [interviewerUserId, setInterviewerUserId] = useState(initial?.interviewerUserId ?? '');
  const [interviewMode, setInterviewMode] = useState<InterviewMode>(initial?.mode ?? 'Online');
  const [start, setStart] = useState(toLocalInput(initial?.scheduledStartUtc));
  const [end, setEnd] = useState(toLocalInput(initial?.scheduledEndUtc));
  const [location, setLocation] = useState(initial?.location ?? '');
  const [meetingLink, setMeetingLink] = useState(initial?.meetingLink ?? '');
  const [notes, setNotes] = useState(initial?.notes ?? '');
  const [clientError, setClientError] = useState('');

  const requiresLink = interviewMode === 'Online';
  const requiresLocation = interviewMode === 'InPerson';

  const managerOptions = useMemo(() => {
    // Keep the currently selected interviewer visible even if the search list changes.
    const known = new Set(hiringManagers.map((m) => m.userId));
    const list = [...hiringManagers];
    if (interviewerUserId && !known.has(interviewerUserId) && initial?.interviewerUserId) {
      list.unshift({ userId: interviewerUserId, fullName: 'Currently assigned manager', email: '' });
    }
    return list;
  }, [hiringManagers, interviewerUserId, initial?.interviewerUserId]);

  const validate = (): string => {
    if (title.trim() === '') return 'Please enter an interview title.';
    if (!interviewerUserId) return 'Please select a hiring manager to interview.';
    if (!start) return 'Please choose a start time.';
    if (!end) return 'Please choose an end time.';
    const startDate = new Date(start);
    const endDate = new Date(end);
    if (startDate.getTime() <= Date.now()) return 'The start time must be in the future.';
    if (endDate.getTime() <= startDate.getTime()) return 'The end time must be after the start time.';
    if (requiresLink && meetingLink.trim() === '') return 'An online interview requires a meeting link.';
    if (requiresLocation && location.trim() === '') return 'An in-person interview requires a location.';
    return '';
  };

  const handleSubmit = (event: React.FormEvent) => {
    event.preventDefault();
    const problem = validate();
    if (problem) {
      setClientError(problem);
      return;
    }
    setClientError('');
    onSubmit({
      roundNumber,
      title: title.trim(),
      interviewerUserId,
      mode: interviewMode,
      scheduledStartUtc: toUtcIso(start),
      scheduledEndUtc: toUtcIso(end),
      location: location.trim() === '' ? null : location.trim(),
      meetingLink: meetingLink.trim() === '' ? null : meetingLink.trim(),
      notes: notes.trim() === '' ? null : notes.trim(),
    });
  };

  return (
    <form className="interview-form" onSubmit={handleSubmit} noValidate>
      {(clientError || serverError) && (
        <p className="auth-alert" role="alert">{clientError || serverError}</p>
      )}

      {mode === 'create' && (
        <label className="auth-field" htmlFor="interview-round">
          <span>Round number</span>
          <input
            id="interview-round"
            type="number"
            min={1}
            value={roundNumber}
            onChange={(e) => setRoundNumber(Math.max(1, Number(e.target.value) || 1))}
            disabled={submitting}
          />
        </label>
      )}

      <label className="auth-field" htmlFor="interview-title">
        <span>Interview title</span>
        <input
          id="interview-title"
          type="text"
          maxLength={200}
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          disabled={submitting}
          required
        />
      </label>

      <label className="auth-field" htmlFor="interview-manager">
        <span>Hiring manager (interviewer)</span>
        <select
          id="interview-manager"
          value={interviewerUserId}
          onChange={(e) => setInterviewerUserId(e.target.value)}
          disabled={submitting}
          required
        >
          <option value="">Select a hiring manager…</option>
          {managerOptions.map((m) => (
            <option key={m.userId} value={m.userId}>
              {m.fullName}{m.email ? ` (${m.email})` : ''}
            </option>
          ))}
        </select>
      </label>

      <label className="auth-field" htmlFor="interview-mode">
        <span>Mode</span>
        <select
          id="interview-mode"
          value={interviewMode}
          onChange={(e) => setInterviewMode(e.target.value as InterviewMode)}
          disabled={submitting}
        >
          {INTERVIEW_MODES.map((m) => (
            <option key={m} value={m}>{INTERVIEW_MODE_LABELS[m]}</option>
          ))}
        </select>
      </label>

      <div className="interview-form__row">
        <label className="auth-field" htmlFor="interview-start">
          <span>Start (your local time)</span>
          <input
            id="interview-start"
            type="datetime-local"
            value={start}
            onChange={(e) => setStart(e.target.value)}
            disabled={submitting}
            required
          />
        </label>
        <label className="auth-field" htmlFor="interview-end">
          <span>End (your local time)</span>
          <input
            id="interview-end"
            type="datetime-local"
            value={end}
            onChange={(e) => setEnd(e.target.value)}
            disabled={submitting}
            required
          />
        </label>
      </div>

      {requiresLink && (
        <label className="auth-field" htmlFor="interview-link">
          <span>Meeting link</span>
          <input
            id="interview-link"
            type="url"
            maxLength={1000}
            value={meetingLink}
            onChange={(e) => setMeetingLink(e.target.value)}
            placeholder="https://…"
            disabled={submitting}
          />
        </label>
      )}

      {requiresLocation && (
        <label className="auth-field" htmlFor="interview-location">
          <span>Location</span>
          <input
            id="interview-location"
            type="text"
            maxLength={500}
            value={location}
            onChange={(e) => setLocation(e.target.value)}
            disabled={submitting}
          />
        </label>
      )}

      <label className="auth-field" htmlFor="interview-notes">
        <span>Notes for the interviewer (optional)</span>
        <textarea
          id="interview-notes"
          rows={3}
          maxLength={2000}
          value={notes}
          onChange={(e) => setNotes(e.target.value)}
          disabled={submitting}
        />
      </label>

      <div className="interview-form__actions">
        <button type="submit" className="auth-button" disabled={submitting}>
          {submitting ? 'Saving…' : submitLabel}
        </button>
        {onCancel && (
          <button
            type="button"
            className="auth-button auth-button--ghost"
            onClick={onCancel}
            disabled={submitting}
          >
            Cancel
          </button>
        )}
      </div>
    </form>
  );
}
