import { useState } from 'react';
import './App.css';

type ConnectionStatus = 'idle' | 'checking' | 'connected' | 'error';

interface HealthResponse {
  status: string;
  service: string;
}

function App() {
  const [status, setStatus] = useState<ConnectionStatus>('idle');
  const [detail, setDetail] = useState<string>('');

  const apiBaseUrl = import.meta.env.VITE_API_BASE_URL;

  const checkHealth = async () => {
    setStatus('checking');
    setDetail('');

    if (!apiBaseUrl) {
      setStatus('error');
      setDetail('VITE_API_BASE_URL is not configured.');
      return;
    }

    try {
      const response = await fetch(`${apiBaseUrl}/api/health`);
      if (!response.ok) {
        throw new Error(`HTTP ${response.status}`);
      }

      const data = (await response.json()) as HealthResponse;
      setStatus('connected');
      setDetail(`${data.service} — ${data.status}`);
    } catch {
      setStatus('error');
      setDetail('');
    }
  };

  const statusMessage: Record<ConnectionStatus, string> = {
    idle: 'Not checked yet',
    checking: 'Checking…',
    connected: 'API connected successfully',
    error: 'Unable to connect to API',
  };

  return (
    <main className="page">
      <section className="card">
        <header className="card__header">
          <p className="eyebrow">Talent Recruitment Platform</p>
          <h1 className="title">AI-Powered Recruitment and Talent Management</h1>
        </header>

        <section className="status" aria-live="polite">
          <h2 className="status__label">Backend Connection Status</h2>
          <div className={`status__badge status__badge--${status}`}>
            <span className="status__dot" aria-hidden="true" />
            <span>{statusMessage[status]}</span>
          </div>
          {detail && <p className="status__detail">{detail}</p>}
        </section>

        <button
          type="button"
          className="button"
          onClick={checkHealth}
          disabled={status === 'checking'}
        >
          Check API Health
        </button>

        <footer className="card__footer">
          <span>Stage 0 · Project Foundation</span>
        </footer>
      </section>
    </main>
  );
}

export default App;
