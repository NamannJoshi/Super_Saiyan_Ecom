import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from '../models/dtos';

/** A human-readable message from an API error (problem+json, validation errors, or transport failure). */
export function problemMessage(error: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0) return "Can't reach the server. Check your connection and try again.";

  const body = error.error as ProblemDetails | string | null;
  if (typeof body === 'string' && body.trim()) return body;
  if (!body || typeof body !== 'object') return fallback;

  if (body.errors) {
    const messages = Object.values(body.errors).flat().filter(Boolean);
    if (messages.length) return messages.join(' ');
  }

  return body.detail || body.title || fallback;
}

/** Seconds from a 429's Retry-After header, if present. */
export function retryAfterSeconds(error: HttpErrorResponse): number | null {
  const value = Number(error.headers.get('Retry-After'));
  return Number.isFinite(value) && value > 0 ? value : null;
}
