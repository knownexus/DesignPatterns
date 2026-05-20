// ─── These types mirror the C# Application/DTOs/ResponseDtos.cs exactly ─────
// If you change a DTO in C#, update this file to match.

export interface CategoryList {
  key:      string;
  label:    string;
  icon:     string;
  color:    string;
  order:    number;
  patterns: PatternSummary[];
}

export interface PatternSummary {
  key:         string;
  categoryKey: string;
  title:       string;
  subtitle:    string;
  tags:        string[];
  order:       number;
}

export interface PatternDetail {
  key:           string;
  categoryKey:   string;
  categoryLabel: string;
  categoryColor: string;
  title:         string;
  subtitle:      string;
  tags:          string[];
  overview:      string;
  diagram?:      string;
  code:          string;
  configExample?: string;
  whenToUse:     string;
  concepts:      Concept[];
  pros:          string[];
  cons:          string[];
  packages:      NuGetPackage[];
  notes:         string[];
}

export interface Concept {
  name:        string;
  description: string;
}

export interface NuGetPackage {
  name:        string;
  description: string;
  command:     string;
}

export interface SearchResult {
  categoryKey:   string;
  categoryLabel: string;
  categoryColor: string;
  patternKey:    string;
  title:         string;
  subtitle:      string;
  tags:          string[];
}

// ─── UI state types ───────────────────────────────────────────────────────────

export type Tab = 'overview' | 'diagram' | 'concepts' | 'code' | 'setup' | 'analysis';

export interface Selection {
  categoryKey: string;
  patternKey:  string;
}

// ─── Playground ───────────────────────────────────────────────────────────────

export type RunStatus = 'Success' | 'CompileError' | 'RuntimeError' | 'Timeout';

export interface CompileError {
  line:    number;
  column:  number;
  message: string;
}

export interface RunResult {
  status:         RunStatus;
  output:         string | null;
  stderr:         string | null;
  errorType:      string | null;
  errorMessage:   string | null;
  stackTrace:     string | null;
  errors:         CompileError[];
  timeoutSeconds: number | null;
}
