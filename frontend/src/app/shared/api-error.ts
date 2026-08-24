import { HttpErrorResponse } from '@angular/common/http';
interface ProblemDetails {
  title?: string;
  errors?: Record<string, string[]>;
}
export function apiErrorMessage(error: unknown, fallback: string): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  const problem = error.error as ProblemDetails | null;
  const messages = problem?.errors ? Object.values(problem.errors).flat() : [];
  if (messages.length > 0) return messages.join(' ');
  if (problem?.title) return problem.title;
  if (error.status === 0) return 'Unable to reach the API. Check that the backend is running.';
  return fallback;
}
