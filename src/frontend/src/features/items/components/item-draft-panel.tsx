import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useCallback, useEffect, useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import {
  applyListingDraft,
  generateListingDraft,
  getListingDraft,
  saveListingDraft,
} from "@/features/items/api/listing-draft-api";
import type { DraftContent, ListingDraft } from "@/features/items/types";

const draftFields = [
  { name: "title", label: "Title" },
  { name: "category", label: "Category" },
  { name: "brand", label: "Brand" },
  { name: "model", label: "Model" },
] as const;

const draftSchema = z.object({
  title: z.string().trim().min(1, "Title is required.").max(150, "Use 150 characters or fewer."),
  description: z.string().trim().max(4000, "Use 4,000 characters or fewer."),
  brand: z.string().trim().max(100, "Use 100 characters or fewer."),
  model: z.string().trim().max(100, "Use 100 characters or fewer."),
  category: z.string().trim().max(100, "Use 100 characters or fewer."),
  conditionNotes: z.string().trim().max(4000, "Use 4,000 characters or fewer."),
  missingInfo: z.string(),
});

type DraftFields = z.infer<typeof draftSchema>;

function draftFormValues(draft: ListingDraft): DraftFields {
  const { title, description, brand, model, category, conditionNotes, missingInfo } = draft;
  return { title, description, brand, model, category, conditionNotes, missingInfo: missingInfo.join("\n") };
}

function draftQueryKey(itemId: string) {
  return ["listing-draft", itemId];
}

export function ItemDraftPanel({ itemId, active }: { itemId: string; active: boolean }) {
  const queryClient = useQueryClient();
  const queryKey = draftQueryKey(itemId);
  const draftQuery = useQuery({
    queryKey,
    queryFn: ({ signal }) => getListingDraft(itemId, signal),
    enabled: active,
  });

  const generate = useMutation({
    mutationFn: () => generateListingDraft(itemId),
    onMutate: () => queryClient.cancelQueries({ queryKey }),
    onSuccess: (draft) => {
      queryClient.setQueryData(queryKey, draft);
    },
  });

  return (
    <Card>
      <CardHeader>
        <CardTitle>Listing draft</CardTitle>
        <CardDescription>Review and edit your draft before applying it to the item.</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        {generate.error ? <p className="text-sm text-red-600" role="alert">{generate.error.message}</p> : null}
        {draftQuery.isError ? (
          <div className="space-y-3">
            <p className="text-sm text-red-600" role="alert">{draftQuery.error.message}</p>
            <Button disabled={draftQuery.isFetching} onClick={() => void draftQuery.refetch()} variant="outline">
              Retry
            </Button>
          </div>
        ) : null}
        {draftQuery.data ? (
          <DraftEditor
            draft={draftQuery.data}
            itemId={itemId}
            canPersist={!draftQuery.isFetching && !draftQuery.isError}
            generatedDraftId={generate.data?.id}
            isGenerating={generate.isPending}
            onGenerate={() => {
              if (window.confirm("Generate a new draft? It will replace the current draft.")) {
                generate.mutate();
              }
            }}
          />
        ) : draftQuery.data === null ? (
          <div className="flex flex-wrap items-center justify-between gap-3">
            <p className="text-sm text-muted-foreground">No draft yet. Generate one from this item’s details.</p>
            <Button disabled={generate.isPending || draftQuery.isFetching || draftQuery.isError} onClick={() => generate.mutate()}>
              {generate.isPending ? "Generating..." : "Generate"}
            </Button>
          </div>
        ) : !draftQuery.isError ? (
          <p className="text-sm text-muted-foreground" role="status">Loading draft...</p>
        ) : null}
      </CardContent>
    </Card>
  );
}

type DraftEditorProps = {
  draft: ListingDraft;
  itemId: string;
  canPersist: boolean;
  generatedDraftId?: string;
  isGenerating: boolean;
  onGenerate: () => void;
};

function DraftEditor({ draft, itemId, canPersist, generatedDraftId, isGenerating, onGenerate }: DraftEditorProps) {
  const queryClient = useQueryClient();
  const [reviewedDraft, setReviewedDraft] = useState(draft);
  const form = useForm<DraftFields>({
    resolver: zodResolver(draftSchema),
    defaultValues: draftFormValues(draft),
  });
  const { reset, formState: { errors, isDirty } } = form;
  const draftChanged = draft !== reviewedDraft;
  const regeneratedHere = draft.id === generatedDraftId && draft.id !== reviewedDraft.id;

  const loadDraft = useCallback((nextDraft: ListingDraft) => {
    reset(draftFormValues(nextDraft));
    setReviewedDraft(nextDraft);
  }, [reset]);

  useEffect(() => {
    if (draftChanged && (!isDirty || regeneratedHere)) {
      loadDraft(draft);
    }
  }, [draft, draftChanged, isDirty, loadDraft, regeneratedHere]);

  const persist = useMutation({
    mutationFn: async ({ content, apply }: { content?: DraftContent; apply: boolean }) => {
      if (content) {
        const saved = await saveListingDraft(itemId, content);
        const cached = queryClient.setQueryData<ListingDraft>(draftQueryKey(itemId), saved);
        loadDraft(cached ?? saved);
      }
      if (apply) {
        await applyListingDraft(itemId);
        await queryClient.invalidateQueries({ queryKey: ["items"] });
      }
      return apply;
    },
    onMutate: () => queryClient.cancelQueries({ queryKey: draftQueryKey(itemId) }),
  });

  const busy = isGenerating || persist.isPending;
  const canSubmit = canPersist && !draftChanged && !busy;

  function submit(apply: boolean) {
    return form.handleSubmit(({ missingInfo, ...values }) => {
      if (!canSubmit) return;

      const content = isDirty
        ? { ...values, missingInfo: missingInfo.split(/\r?\n/).map((line) => line.trim()).filter(Boolean) }
        : undefined;
      persist.mutate({ content, apply });
    });
  }

  return (
    <form className="space-y-5" noValidate onSubmit={submit(false)}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-sm font-medium text-muted-foreground">
          {reviewedDraft.isAiGenerated ? "AI-generated draft" : "Template draft"}
        </p>
        <Button disabled={busy} onClick={onGenerate} type="button" variant="outline">
          {isGenerating ? "Generating..." : "Generate again"}
        </Button>
      </div>

      {draftChanged && isDirty && !regeneratedHere ? (
        <div className="space-y-2 rounded-xl border border-amber-200 bg-amber-50 p-3">
          <p className="text-sm text-amber-900" role="alert">
            This draft changed in another session. Load the latest draft before saving or applying it.
          </p>
          <Button disabled={busy || !canPersist} onClick={() => loadDraft(draft)} type="button" variant="outline">
            Discard edits and load latest
          </Button>
        </div>
      ) : null}

      <fieldset className="space-y-4" disabled={busy}>
        <div className="grid gap-4 sm:grid-cols-2">
          {draftFields.map(({ name, label }) => (
            <div className="space-y-2" key={name}>
              <Label htmlFor={`draft-${name}`}>{label}</Label>
              <Input id={`draft-${name}`} className="h-12 text-base" aria-invalid={Boolean(errors[name])} {...form.register(name)} />
              {errors[name] ? <p className="text-sm text-red-600" role="alert">{errors[name].message}</p> : null}
            </div>
          ))}
        </div>

        <div className="space-y-2">
          <Label htmlFor="draft-description">Description</Label>
          <Textarea id="draft-description" className="text-base" aria-invalid={Boolean(errors.description)} {...form.register("description")} />
          {errors.description ? <p className="text-sm text-red-600" role="alert">{errors.description.message}</p> : null}
        </div>

        <div className="space-y-2">
          <Label htmlFor="draft-condition-notes">Condition notes</Label>
          <Textarea id="draft-condition-notes" className="min-h-24 text-base" aria-invalid={Boolean(errors.conditionNotes)} {...form.register("conditionNotes")} />
          {errors.conditionNotes ? <p className="text-sm text-red-600" role="alert">{errors.conditionNotes.message}</p> : null}
        </div>

        <div className="space-y-2">
          <Label htmlFor="draft-missing-info">Missing information</Label>
          <Textarea
            id="draft-missing-info"
            aria-describedby="draft-missing-info-hint"
            className="min-h-24 text-base"
            {...form.register("missingInfo")}
          />
          <p id="draft-missing-info-hint" className="text-sm text-muted-foreground">Enter one detail to check per line.</p>
        </div>
      </fieldset>

      {persist.error ? <p className="text-sm text-red-600" role="alert">{persist.error.message}</p> : null}
      {persist.isSuccess && !isDirty && !draftChanged ? (
        <p className="text-sm text-muted-foreground" role="status">
          {persist.data ? "Draft applied to the item." : "Draft saved."}
        </p>
      ) : null}

      <div className="flex flex-wrap justify-end gap-3">
        <Button disabled={!canSubmit || !isDirty} type="submit" variant="outline">
          {persist.isPending && !persist.variables.apply ? "Saving..." : "Save draft"}
        </Button>
        <Button disabled={!canSubmit} onClick={submit(true)} type="button">
          {persist.isPending && persist.variables.apply ? "Applying..." : "Apply to item"}
        </Button>
      </div>
    </form>
  );
}
