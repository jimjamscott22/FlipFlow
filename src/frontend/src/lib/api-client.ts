import { env } from "@/lib/env";

/** Fired when the API answers 401 "passcode_required", so the passcode screen can appear. */
export const PASSCODE_REQUIRED_EVENT = "flipflow:passcode-required";

type ErrorPayload = {
  message?: string;
  title?: string;
  code?: string;
  errors?: { error?: string }[] | Record<string, string[]>;
};

export class ApiError extends Error {
  constructor(message: string, readonly status: number) {
    super(message);
  }
}

export function resolveApiAssetUrl(path: string | null | undefined) {
  if (!path) {
    return null;
  }

  if (/^https?:\/\//i.test(path)) {
    return path;
  }

  const normalized = path.startsWith("/") ? path : `/${path}`;

  // Uploaded photos are served by the same origin. Only an absolute API base
  // URL (a custom VITE_API_BASE_URL) needs its origin prepended.
  return /^https?:\/\//i.test(env.apiBaseUrl)
    ? `${new URL(env.apiBaseUrl).origin}${normalized}`
    : normalized;
}

export async function apiRequest<T>(path: string, options: RequestInit = {}) {
  const headers = new Headers(options.headers);
  const isFormData = options.body instanceof FormData;

  if (!isFormData && options.body !== undefined && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const response = await fetch(`${env.apiBaseUrl}${path}`, {
    credentials: "same-origin",
    ...options,
    headers,
  });

  if (!response.ok) {
    const payload: ErrorPayload | null = await response.json().catch(() => null);

    if (response.status === 401 && payload?.code === "passcode_required") {
      window.dispatchEvent(new Event(PASSCODE_REQUIRED_EVENT));
    }

    const errors = payload?.errors;
    const firstError = Array.isArray(errors) ? errors[0]?.error : Object.values(errors ?? {})[0]?.[0];
    const message = payload?.message ?? firstError ?? payload?.title ?? "The request could not be completed.";

    throw new ApiError(message, response.status);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const contentType = response.headers.get("Content-Type");

  if (!contentType?.includes("application/json")) {
    return undefined as T;
  }

  return (await response.json()) as T;
}
