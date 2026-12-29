import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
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
        {draftQuery.data ? (
          <DraftEditor
            key={draftQuery.data.id}
            draft={draftQuery.data}
            itemId={itemId}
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
            <Button disabled={generate.isPending || draftQuery.isFetching} onClick={() => generate.mutate()}>
              {generate.isPending ? "Generating..." : "Generate"}
            </Button>
          </div>
        ) : draftQuery.isError ? (
          <div className="space-y-3">
            <p className="text-sm text-red-600" role="alert">{draftQuery.error.message}</p>
            <Button disabled={draftQuery.isFetching} onClick={() => void draftQuery.refetch()} variant="outline">
              Retry
            </Button>
          </div>
        ) : (
          <p className="text-sm text-muted-foreground" role="status">Loading draft...</p>
        )}
      </CardContent>
    </Card>
  );
}

type DraftEditorProps = {
  draft: ListingDraft;
  itemId: string;
  isGenerating: boolean;
  onGenerate: () => void;
};

function DraftEditor({ draft, itemId, isGenerating, onGenerate }: DraftEditorProps) {
  const queryClient = useQueryClient();
  const form = useForm<DraftFields>({
    resolver: zodResolver(draftSchema),
    defaultValues: draftFormValues(draft),
  });
  const { errors, isDirty } = form.formState;

  const persist = useMutation({
    mutationFn: async ({ content, apply }: { content?: DraftContent; apply: boolean }) => {
      if (content) {
        const saved = await saveListingDraft(itemId, content);
        queryClient.setQueryData(draftQueryKey(itemId), saved);
        form.reset(draftFormValues(saved));
      }
      if (apply) {
        await applyListingDraft(itemId);
        await queryClient.invalidateQueries({ queryKey: ["items"] });
      }
      return apply;
    },
    onMutate: () => queryClient.cancelQueries({ queryKey: draftQueryKey(itemId) }),
  });

  function submit(apply: boolean) {
    return form.handleSubmit(({ missingInfo, ...values }) => {
      const content = isDirty
        ? { ...values, missingInfo: missingInfo.split(/\r?\n/).map((line) => line.trim()).filter(Boolean) }
        : undefined;
      persist.mutate({ content, apply });
    });
  }

  const busy = isGenerating || persist.isPending;

  return (
    <form className="space-y-5" noValidate onSubmit={submit(false)}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-sm font-medium text-muted-foreground">
          {draft.isAiGenerated ? "AI-generated draft" : "Template draft"}
        </p>
        <Button disabled={busy} onClick={onGenerate} type="button" variant="outline">
          {isGenerating ? "Generating..." : "Generate again"}
        </Button>
      </div>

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
      {persist.isSuccess && !isDirty ? (
        <p className="text-sm text-muted-foreground" role="status">
          {persist.data ? "Draft applied to the item." : "Draft saved."}
        </p>
      ) : null}

      <div className="flex flex-wrap justify-end gap-3">
        <Button disabled={busy || !isDirty} type="submit" variant="outline">
          {persist.isPending && !persist.variables.apply ? "Saving..." : "Save draft"}
        </Button>
        <Button disabled={busy} onClick={submit(true)} type="button">
          {persist.isPending && persist.variables.apply ? "Applying..." : "Apply to item"}
        </Button>
      </div>
    </form>
  );
}
