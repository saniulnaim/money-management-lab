import { HttpErrorResponse } from '@angular/common/http';

export interface StripePermission {
  /** Dashboard name, e.g. "Balance Read". */
  name: string;
  /** Permission code, e.g. "balance_read". */
  code: string;
}

/** Shape of ASP.NET Core ProblemDetails (+ the Stripe extras our backend adds). */
interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
  stripeErrorCode?: string | null;
  stripeRequestLogUrl?: string | null;
  missingPermissions?: StripePermission[];
  permissionsEditUrl?: string | null;
}

export interface ApiError {
  status: number;
  message: string;
  details: string[];
  stripeRequestLogUrl?: string | null;
  /** Filled when the restricted key lacks a permission (HTTP 403 from Stripe). */
  missingPermissions: StripePermission[];
  permissionsEditUrl?: string | null;
}

export function toApiError(err: unknown): ApiError {
  if (!(err instanceof HttpErrorResponse)) {
    return { status: 0, message: 'Unexpected error', details: [String(err)], missingPermissions: [] };
  }
  if (err.status === 0) {
    return {
      status: 0,
      message: 'Cannot reach the backend. Is the API running on http://localhost:5000?',
      details: [],
      missingPermissions: [],
    };
  }

  const body = err.error as ProblemDetails | null;
  const details = body?.errors ? Object.values(body.errors).flat() : [];
  const missingPermissions = body?.missingPermissions ?? [];
  if (body?.stripeErrorCode && missingPermissions.length === 0) details.push(`Stripe code: ${body.stripeErrorCode}`);

  return {
    status: err.status,
    // A permission error gets its own panel, so keep the headline short.
    message: missingPermissions.length > 0 ? 'Your restricted key is missing a permission.' : (body?.detail ?? body?.title ?? err.message),
    details,
    stripeRequestLogUrl: body?.stripeRequestLogUrl,
    missingPermissions,
    permissionsEditUrl: body?.permissionsEditUrl,
  };
}
