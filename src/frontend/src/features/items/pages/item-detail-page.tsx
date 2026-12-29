import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Trash2 } from "lucide-react";
import { useRef, useState, type ReactNode } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { deleteItem, getItem, updateItem } from "@/features/items/api/items-api";
import { ItemDraftPanel } from "@/features/items/components/item-draft-panel";
import { ItemEditorForm } from "@/features/items/components/item-editor-form";
import { PhotoManager } from "@/features/items/components/photo-manager";
import { itemConditionLabels, itemStatusLabels, type SaveItemPayload } from "@/features/items/types";

export function ItemDetailPage() {
  const { itemId } = useParams<{ itemId: string }>();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const itemQuery = useQuery({
    queryKey: ["items", itemId],
    queryFn: () => getItem(itemId!),
    enabled: Boolean(itemId),
  });

  const updateMutation = useMutation({
    mutationFn: (payload: SaveItemPayload) => updateItem(itemId!, payload),
    onSuccess: async (updatedItem) => {
      queryClient.setQueryData(["items", itemId], updatedItem);
      await queryClient.invalidateQueries({ queryKey: ["items"] });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: () => deleteItem(itemId!),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["items"] });
      navigate("/items");
    },
  });

  if (!itemId) {
    return <p className="text-sm text-red-600">A valid item id is required.</p>;
  }

  if (itemQuery.isLoading) {
    return <p className="text-sm text-muted-foreground">Loading item details...</p>;
  }

  if (itemQuery.isError || !itemQuery.data) {
    return <p className="text-sm text-red-600">{itemQuery.error?.message ?? "Item not found."}</p>;
  }

  const item = itemQuery.data;

  return (
    <div className="space-y-6">
      <section className="rounded-[2rem] bg-white/80 px-5 py-6 shadow-panel sm:px-8 sm:py-8 backdrop-blur">
        <div className="flex flex-col gap-6 lg:flex-row lg:items-end lg:justify-between">
          <div>
            <div className="flex flex-wrap gap-2">
              <Chip label={itemStatusLabels[item.status]} tone="slate" />
              <Chip label={itemConditionLabels[item.condition]} tone="amber" />
            </div>
            <h2 className="mt-4 text-2xl font-bold text-slate-950 sm:text-3xl">{item.title}</h2>
            {[`${item.brand} ${item.model}`.trim(), item.category].filter(Boolean).length > 0 ? (
              <p className="mt-2 text-sm text-muted-foreground">
                {[`${item.brand} ${item.model}`.trim(), item.category].filter(Boolean).join(" · ")}
              </p>
            ) : null}
          </div>

          <div className="grid grid-cols-3 gap-2 sm:gap-3">
            <MetricCard label="Asking price" value={formatCurrency(item.askingPrice)} />
            <MetricCard label="Photos" value={`${item.photos.length}`} />
            <MetricCard label="Last updated" value={formatDateTime(item.updatedAtUtc)} />
          </div>
        </div>
      </section>

      <ItemDetailTabs key={item.id} itemId={item.id}>
        <div className="grid gap-6 xl:grid-cols-[1.25fr_0.85fr]">
          <Card className="order-2 xl:order-1">
            <CardHeader>
              <CardTitle>Edit item</CardTitle>
              <CardDescription>
                Keep the inventory record accurate before you turn it into marketplace content.
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              {updateMutation.error ? (
                <p className="text-sm text-red-600">{updateMutation.error.message}</p>
              ) : null}

              <ItemEditorForm
                initialValues={{
                  title: item.title,
                  brand: item.brand,
                  model: item.model,
                  category: item.category,
                  condition: item.condition,
                  description: item.description,
                  askingPrice: item.askingPrice,
                  status: item.status,
                }}
                isSubmitting={updateMutation.isPending}
                onSubmit={(values) => updateMutation.mutate(values)}
                submitLabel="Save changes"
              />
              {item.conditionNotes ? (
                <div className="space-y-2 border-t border-slate-200 pt-4">
                  <h4 className="text-sm font-medium">Condition notes</h4>
                  <p className="whitespace-pre-wrap break-words text-sm text-muted-foreground">{item.conditionNotes}</p>
                </div>
              ) : null}
            </CardContent>
          </Card>

          <div className="order-1 space-y-6 xl:order-2">
            <Card>
              <CardHeader>
                <CardTitle>Photos</CardTitle>
                <CardDescription>
                  Add several at once from your gallery, or take them one by one with the camera.
                </CardDescription>
              </CardHeader>
              <CardContent>
                <PhotoManager itemId={item.id} photos={item.photos} />
              </CardContent>
            </Card>

            <Card className="border-red-100">
              <CardHeader>
                <CardTitle>Delete item</CardTitle>
                <CardDescription>
                  Remove this item and its stored photo references from your workspace.
                </CardDescription>
              </CardHeader>
              <CardContent>
                {deleteMutation.error ? (
                  <p className="mb-3 text-sm text-red-600">{deleteMutation.error.message}</p>
                ) : null}

                <Button
                  disabled={deleteMutation.isPending}
                  onClick={() => {
                    if (window.confirm("Delete this item? This cannot be undone.")) {
                      deleteMutation.mutate();
                    }
                  }}
                  variant="outline"
                >
                  <Trash2 className="mr-2 h-4 w-4" />
                  {deleteMutation.isPending ? "Deleting..." : "Delete item"}
                </Button>
              </CardContent>
            </Card>
          </div>
        </div>
      </ItemDetailTabs>
    </div>
  );
}

const detailTabs = ["Details", "Draft"] as const;
type DetailTab = (typeof detailTabs)[number];

function ItemDetailTabs({ itemId, children }: { itemId: string; children: ReactNode }) {
  const [activeTab, setActiveTab] = useState<DetailTab>("Details");
  const tabButtons = useRef<Partial<Record<DetailTab, HTMLButtonElement | null>>>({});

  return (
    <div className="space-y-4">
      <div aria-label="Item detail" className="inline-flex gap-1 rounded-2xl bg-white/80 p-1 shadow-panel" role="tablist">
        {detailTabs.map((tab, index) => (
          <Button
            key={tab}
            ref={(button) => { tabButtons.current[tab] = button; }}
            id={`item-tab-${tab}`}
            aria-controls={`item-panel-${tab}`}
            aria-selected={activeTab === tab}
            onClick={() => setActiveTab(tab)}
            onKeyDown={(event) => {
              let nextTab: DetailTab;
              switch (event.key) {
                case "ArrowLeft":
                case "ArrowRight":
                  nextTab = detailTabs[1 - index];
                  break;
                case "Home":
                  nextTab = "Details";
                  break;
                case "End":
                  nextTab = "Draft";
                  break;
                default:
                  return;
              }
              event.preventDefault();
              setActiveTab(nextTab);
              tabButtons.current[nextTab]?.focus();
            }}
            role="tab"
            tabIndex={activeTab === tab ? 0 : -1}
            type="button"
            variant={activeTab === tab ? "default" : "ghost"}
          >
            {tab}
          </Button>
        ))}
      </div>
      <div id="item-panel-Details" aria-labelledby="item-tab-Details" hidden={activeTab !== "Details"} role="tabpanel" tabIndex={0}>
        {children}
      </div>
      <div id="item-panel-Draft" aria-labelledby="item-tab-Draft" hidden={activeTab !== "Draft"} role="tabpanel" tabIndex={0}>
        <ItemDraftPanel itemId={itemId} active={activeTab === "Draft"} />
      </div>
    </div>
  );
}

function MetricCard({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-2xl bg-slate-950 px-3 py-3 text-white sm:rounded-3xl sm:px-5 sm:py-4">
      <p className="text-[10px] uppercase tracking-[0.12em] text-slate-400 sm:text-xs sm:tracking-[0.18em]">{label}</p>
      <p className="mt-1 text-sm font-semibold sm:mt-2 sm:text-lg">{value}</p>
    </div>
  );
}

function Chip({ label, tone }: { label: string; tone: "slate" | "amber" }) {
  return (
    <span
      className={
        tone === "amber"
          ? "rounded-full bg-amber-100 px-3 py-1 text-xs font-semibold uppercase tracking-[0.18em] text-amber-800"
          : "rounded-full bg-slate-100 px-3 py-1 text-xs font-semibold uppercase tracking-[0.18em] text-slate-700"
      }
    >
      {label}
    </span>
  );
}

function formatCurrency(value: number) {
  return new Intl.NumberFormat("en-US", {
    style: "currency",
    currency: "USD",
  }).format(value);
}

function formatDateTime(value: string) {
  return new Intl.DateTimeFormat("en-US", {
    month: "short",
    day: "numeric",
    hour: "numeric",
    minute: "2-digit",
  }).format(new Date(value));
}
