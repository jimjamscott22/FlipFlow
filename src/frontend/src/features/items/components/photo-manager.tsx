import { useRef, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, ArrowRight, Camera, ImagePlus, RotateCw, Star, Trash2, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  deleteItemPhoto,
  getItemPhotoUrl,
  reorderItemPhotos,
  setItemCoverPhoto,
  uploadItemPhoto,
} from "@/features/items/api/items-api";
import type { ItemDetail, ItemPhoto } from "@/features/items/types";

type PendingUpload = {
  key: string;
  file: File;
  previewUrl: string;
  progress: number;
  status: "queued" | "uploading" | "failed";
  error?: string;
};

type PhotoManagerProps = {
  itemId: string;
  photos: ItemPhoto[];
  maxPhotos?: number;
};

let uploadCounter = 0;

export function PhotoManager({ itemId, photos, maxPhotos = 12 }: PhotoManagerProps) {
  const queryClient = useQueryClient();
  const [pending, setPending] = useState<PendingUpload[]>([]);
  const [actionError, setActionError] = useState<string | null>(null);
  const [busyPhotoId, setBusyPhotoId] = useState<string | null>(null);
  const galleryInput = useRef<HTMLInputElement>(null);
  const cameraInput = useRef<HTMLInputElement>(null);
  // Uploads run one at a time: simpler on a phone's connection, and the server keeps order.
  const queueRunning = useRef(false);
  const pendingRef = useRef<PendingUpload[]>([]);

  const remainingSlots = Math.max(0, maxPhotos - photos.length - pending.length);

  function updatePending(next: PendingUpload[]) {
    pendingRef.current = next;
    setPending(next);
  }

  function patchPending(key: string, patch: Partial<PendingUpload>) {
    updatePending(pendingRef.current.map((entry) => (entry.key === key ? { ...entry, ...patch } : entry)));
  }

  function removePending(key: string) {
    const entry = pendingRef.current.find((candidate) => candidate.key === key);
    if (entry) {
      URL.revokeObjectURL(entry.previewUrl);
    }
    updatePending(pendingRef.current.filter((candidate) => candidate.key !== key));
  }

  async function refreshItem() {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ["items", itemId] }),
      queryClient.invalidateQueries({ queryKey: ["items"], exact: true }),
    ]);
  }

  async function runQueue() {
    if (queueRunning.current) {
      return;
    }

    queueRunning.current = true;
    try {
      let next = pendingRef.current.find((entry) => entry.status === "queued");
      while (next) {
        const { key, file } = next;
        patchPending(key, { status: "uploading", progress: 0, error: undefined });

        try {
          await uploadItemPhoto(itemId, file, (fraction) => patchPending(key, { progress: fraction }));
          await refreshItem();
          removePending(key);
        } catch (error) {
          patchPending(key, {
            status: "failed",
            error: error instanceof Error ? error.message : "The photo could not be uploaded.",
          });
        }

        next = pendingRef.current.find((entry) => entry.status === "queued");
      }
    } finally {
      queueRunning.current = false;
    }
  }

  function addFiles(fileList: FileList | null) {
    if (!fileList || fileList.length === 0) {
      return;
    }

    setActionError(null);
    const accepted = Array.from(fileList).slice(0, remainingSlots);
    const skipped = fileList.length - accepted.length;

    if (skipped > 0) {
      setActionError(`Only ${maxPhotos} photos fit on an item; ${skipped} not added.`);
    }

    updatePending([
      ...pendingRef.current,
      ...accepted.map((file) => ({
        key: `upload-${uploadCounter++}`,
        file,
        previewUrl: URL.createObjectURL(file),
        progress: 0,
        status: "queued" as const,
      })),
    ]);
    void runQueue();
  }

  function retry(key: string) {
    patchPending(key, { status: "queued", error: undefined, progress: 0 });
    void runQueue();
  }

  async function runPhotoAction(photoId: string, action: () => Promise<unknown>) {
    setActionError(null);
    setBusyPhotoId(photoId);
    try {
      await action();
      await refreshItem();
    } catch (error) {
      setActionError(error instanceof Error ? error.message : "That change could not be saved.");
    } finally {
      setBusyPhotoId(null);
    }
  }

  function move(photo: ItemPhoto, direction: -1 | 1) {
    const ids = photos.map((entry) => entry.id);
    const index = ids.indexOf(photo.id);
    const target = index + direction;
    if (target < 0 || target >= ids.length) {
      return;
    }
    [ids[index], ids[target]] = [ids[target], ids[index]];

    return runPhotoAction(photo.id, async () => {
      const updated = await reorderItemPhotos(itemId, ids);
      queryClient.setQueryData<ItemDetail>(["items", itemId], updated);
    });
  }

  return (
    <div className="space-y-4">
      <div className="grid grid-cols-2 gap-3">
        <Button
          className="h-14 text-base"
          disabled={remainingSlots === 0}
          onClick={() => cameraInput.current?.click()}
          type="button"
        >
          <Camera className="mr-2 h-5 w-5" />
          Take photo
        </Button>
        <Button
          className="h-14 text-base"
          disabled={remainingSlots === 0}
          onClick={() => galleryInput.current?.click()}
          type="button"
          variant="outline"
        >
          <ImagePlus className="mr-2 h-5 w-5" />
          From gallery
        </Button>
      </div>

      {/* capture opens the rear camera on phones; desktops fall back to a normal file picker. */}
      <input
        ref={cameraInput}
        accept="image/*"
        capture="environment"
        className="sr-only"
        data-testid="camera-input"
        onChange={(event) => {
          addFiles(event.target.files);
          event.currentTarget.value = "";
        }}
        type="file"
      />
      <input
        ref={galleryInput}
        accept="image/jpeg,image/png,image/webp"
        className="sr-only"
        data-testid="gallery-input"
        multiple
        onChange={(event) => {
          addFiles(event.target.files);
          event.currentTarget.value = "";
        }}
        type="file"
      />

      <p className="text-xs text-muted-foreground">
        {photos.length} of {maxPhotos} photos · JPG, PNG or WEBP up to 25 MB. Photos are straightened, shrunk and
        stripped of location data on the server. The cover photo always shows first; to change it, use the star.
      </p>

      {actionError ? <p className="text-sm text-red-600">{actionError}</p> : null}

      {pending.length > 0 ? (
        <ul className="space-y-2">
          {pending.map((entry) => (
            <li key={entry.key} className="flex items-center gap-3 rounded-2xl border border-slate-200 bg-white p-2">
              <img alt="" className="h-14 w-14 shrink-0 rounded-xl object-cover" src={entry.previewUrl} />
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-medium text-slate-900">{entry.file.name}</p>
                {entry.status === "failed" ? (
                  <p className="text-xs text-red-600">{entry.error}</p>
                ) : (
                  <div
                    aria-label="Upload progress"
                    aria-valuemax={100}
                    aria-valuemin={0}
                    aria-valuenow={Math.round(entry.progress * 100)}
                    className="mt-2 h-2 overflow-hidden rounded-full bg-slate-100"
                    role="progressbar"
                  >
                    <div
                      className="h-full bg-amber-400 transition-[width]"
                      style={{ width: `${entry.status === "queued" ? 0 : Math.max(4, entry.progress * 100)}%` }}
                    />
                  </div>
                )}
              </div>
              {entry.status === "failed" ? (
                <IconButton label="Retry upload" onClick={() => retry(entry.key)}>
                  <RotateCw className="h-5 w-5" />
                </IconButton>
              ) : null}
              {entry.status !== "uploading" ? (
                <IconButton label="Dismiss" onClick={() => removePending(entry.key)}>
                  <X className="h-5 w-5" />
                </IconButton>
              ) : null}
            </li>
          ))}
        </ul>
      ) : null}

      {photos.length === 0 && pending.length === 0 ? (
        <div className="rounded-3xl bg-slate-50 px-5 py-8 text-center">
          <Camera className="mx-auto h-8 w-8 text-slate-400" />
          <p className="mt-3 text-sm text-muted-foreground">No photos yet. Take a few from different angles.</p>
        </div>
      ) : null}

      {photos.length > 0 ? (
        <ul className="grid grid-cols-1 gap-3 sm:grid-cols-3 xl:grid-cols-2">
          {photos.map((photo, index) => {
            const imageUrl = getItemPhotoUrl(photo.relativePath);
            const busy = busyPhotoId === photo.id;

            return (
              <li
                key={photo.id}
                className="overflow-hidden rounded-3xl border border-slate-200 bg-white"
                data-testid="photo-tile"
              >
                <div className="relative aspect-[4/3] bg-slate-100">
                  {imageUrl ? (
                    <img alt={photo.fileName} className="h-full w-full object-cover" loading="lazy" src={imageUrl} />
                  ) : null}
                  {photo.isCover ? (
                    <span className="absolute left-2 top-2 rounded-full bg-amber-400 px-2 py-1 text-[11px] font-semibold uppercase tracking-[0.14em] text-slate-950">
                      Cover
                    </span>
                  ) : null}
                </div>
                <div className="flex flex-wrap items-center justify-center gap-1 p-1.5">
                  <IconButton disabled={busy || index <= 1 || photo.isCover} label="Move earlier" onClick={() => void move(photo, -1)}>
                    <ArrowLeft className="h-5 w-5" />
                  </IconButton>
                  <IconButton
                    disabled={busy || photo.isCover}
                    label="Set as cover"
                    onClick={() =>
                      void runPhotoAction(photo.id, async () => {
                        const updated = await setItemCoverPhoto(itemId, photo.id);
                        queryClient.setQueryData<ItemDetail>(["items", itemId], updated);
                      })
                    }
                  >
                    <Star className="h-5 w-5" />
                  </IconButton>
                  <IconButton
                    disabled={busy || index === photos.length - 1 || photo.isCover}
                    label="Move later"
                    onClick={() => void move(photo, 1)}
                  >
                    <ArrowRight className="h-5 w-5" />
                  </IconButton>
                  <IconButton
                    className="text-red-600"
                    disabled={busy}
                    label="Delete photo"
                    onClick={() => {
                      if (window.confirm("Delete this photo?")) {
                        void runPhotoAction(photo.id, () => deleteItemPhoto(itemId, photo.id));
                      }
                    }}
                  >
                    <Trash2 className="h-5 w-5" />
                  </IconButton>
                </div>
              </li>
            );
          })}
        </ul>
      ) : null}
    </div>
  );
}

type IconButtonProps = {
  label: string;
  onClick: () => void;
  disabled?: boolean;
  className?: string;
  children: React.ReactNode;
};

/** A 44x44 px tap target, the minimum comfortable size on a phone. */
function IconButton({ label, onClick, disabled, className, children }: IconButtonProps) {
  return (
    <button
      aria-label={label}
      className={`flex h-11 w-11 shrink-0 items-center justify-center rounded-xl text-slate-600 transition hover:bg-slate-100 disabled:opacity-30 ${className ?? ""}`}
      disabled={disabled}
      onClick={onClick}
      title={label}
      type="button"
    >
      {children}
    </button>
  );
}
