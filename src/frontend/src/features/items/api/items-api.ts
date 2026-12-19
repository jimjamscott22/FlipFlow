import { PASSCODE_REQUIRED_EVENT, apiRequest, resolveApiAssetUrl } from "@/lib/api-client";
import { env } from "@/lib/env";
import type { ItemDetail, ItemPhoto, ItemSummary, SaveItemPayload } from "@/features/items/types";

export function getItems() {
  return apiRequest<ItemSummary[]>("/items", {
    method: "GET",
  });
}

export function getItem(itemId: string) {
  return apiRequest<ItemDetail>(`/items/${itemId}`, {
    method: "GET",
  });
}

export function createItem(payload: SaveItemPayload) {
  return apiRequest<ItemDetail>("/items", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function updateItem(itemId: string, payload: SaveItemPayload) {
  return apiRequest<ItemDetail>(`/items/${itemId}`, {
    method: "PUT",
    body: JSON.stringify(payload),
  });
}

export function deleteItem(itemId: string) {
  return apiRequest<void>(`/items/${itemId}`, {
    method: "DELETE",
  });
}

/**
 * Uploads one photo with progress reporting. fetch() cannot report upload progress, so this
 * uses XMLHttpRequest. Resolves with the stored photo, rejects with a readable message.
 */
export function uploadItemPhoto(itemId: string, file: File, onProgress?: (fraction: number) => void) {
  return new Promise<ItemPhoto>((resolve, reject) => {
    const formData = new FormData();
    formData.set("file", file);

    const request = new XMLHttpRequest();
    request.open("POST", `${env.apiBaseUrl}/items/${itemId}/photos`);
    request.withCredentials = true;

    request.upload.onprogress = (event) => {
      if (event.lengthComputable) {
        onProgress?.(event.loaded / event.total);
      }
    };

    request.onload = () => {
      let payload: { message?: string; code?: string; errors?: { error?: string }[] } | null = null;
      try {
        payload = JSON.parse(request.responseText);
      } catch {
        payload = null;
      }

      if (request.status >= 200 && request.status < 300 && payload) {
        resolve(payload as unknown as ItemPhoto);
        return;
      }

      if (request.status === 401 && payload?.code === "passcode_required") {
        window.dispatchEvent(new Event(PASSCODE_REQUIRED_EVENT));
      }

      reject(
        new Error(
          request.status === 413
            ? "That photo is too large (25 MB maximum)."
            : (payload?.errors?.[0]?.error ?? payload?.message ?? "The photo could not be uploaded."),
        ),
      );
    };

    request.onerror = () => reject(new Error("Network problem while uploading. Check the Wi-Fi connection and retry."));
    request.send(formData);
  });
}

export function deleteItemPhoto(itemId: string, photoId: string) {
  return apiRequest<void>(`/items/${itemId}/photos/${photoId}`, { method: "DELETE" });
}

export function setItemCoverPhoto(itemId: string, photoId: string) {
  return apiRequest<ItemDetail>(`/items/${itemId}/photos/${photoId}/cover`, { method: "PUT" });
}

export function reorderItemPhotos(itemId: string, photoIds: string[]) {
  return apiRequest<ItemDetail>(`/items/${itemId}/photos/order`, {
    method: "PUT",
    body: JSON.stringify({ photoIds }),
  });
}

export function getItemPhotoUrl(relativePath: string | null | undefined) {
  return resolveApiAssetUrl(relativePath);
}
