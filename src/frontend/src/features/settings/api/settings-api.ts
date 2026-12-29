import { apiRequest } from "@/lib/api-client";

export const photoRetentionModes = ["Keep", "Archive", "Delete"] as const;

export type AppSettings = {
  lmStudioBaseUrl: string;
  lmStudioModel: string;
  lmStudioTimeoutSeconds: number;
  lmStudioMaxImages: number;
  defaultPickupNote: string;
  currency: string;
  locale: string;
  photoRetentionMode: (typeof photoRetentionModes)[number];
  photoRetentionDays: number;
};

export function getSettings(signal?: AbortSignal) {
  return apiRequest<AppSettings>("/settings", { signal });
}

export function saveSettings(settings: AppSettings) {
  return apiRequest<AppSettings>("/settings", { method: "PUT", body: JSON.stringify(settings) });
}
