import type { DraftContent, ListingDraft } from "@/features/items/types";
import { ApiError, apiRequest } from "@/lib/api-client";

export async function getListingDraft(itemId: string, signal?: AbortSignal) {
  try {
    return await apiRequest<ListingDraft>(`/items/${itemId}/draft`, { signal });
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) {
      return null;
    }
    throw error;
  }
}

export function generateListingDraft(itemId: string) {
  return apiRequest<ListingDraft>(`/items/${itemId}/draft/generate`, { method: "POST" });
}

export function saveListingDraft(itemId: string, content: DraftContent) {
  return apiRequest<ListingDraft>(`/items/${itemId}/draft`, {
    method: "PUT",
    body: JSON.stringify(content),
  });
}

export function applyListingDraft(itemId: string) {
  return apiRequest<void>(`/items/${itemId}/draft/apply`, { method: "POST" });
}
