/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Base URL of the Talent Recruitment API, e.g. http://localhost:5119 */
  readonly VITE_API_BASE_URL: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
