import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useCallback, useEffect, useState } from "react";
import { useForm, useWatch } from "react-hook-form";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { accessQueryKey, getAccessStatus } from "@/features/access/api/access-api";
import { getSettings, photoRetentionModes, saveSettings, type AppSettings } from "@/features/settings/api/settings-api";

const settingsQueryKey = ["settings"] as const;

export function SettingsPage() {
  const settings = useQuery({ queryKey: settingsQueryKey, queryFn: ({ signal }) => getSettings(signal) });
  const access = useQuery({ queryKey: accessQueryKey, queryFn: getAccessStatus });

  return (
    <div className="max-w-4xl space-y-6">
      <h2 className="text-2xl font-bold text-slate-950 sm:text-3xl">Settings</h2>

      {settings.isError ? (
        <Card>
          <CardContent className="space-y-3 pt-6">
            <p className="text-sm text-red-600" role="alert">{settings.error.message}</p>
            <Button disabled={settings.isFetching} onClick={() => void settings.refetch()} variant="outline">Retry</Button>
          </CardContent>
        </Card>
      ) : null}

      {settings.data ? (
        <SettingsForm settings={settings.data} canSave={!settings.isFetching && !settings.isError} />
      ) : !settings.isError ? (
        <p className="text-sm text-muted-foreground" role="status">Loading settings...</p>
      ) : null}

      <Card>
        <CardHeader>
          <CardTitle>Security</CardTitle>
          <CardDescription>Manage the shared passcode through the server configuration.</CardDescription>
        </CardHeader>
        <CardContent>
          <p className="text-sm font-medium">
            Passcode {access.data ? (access.data.required ? "enabled" : "disabled") : "status unavailable"}
          </p>
        </CardContent>
      </Card>
    </div>
  );
}

function SettingsForm({ settings, canSave }: { settings: AppSettings; canSave: boolean }) {
  const queryClient = useQueryClient();
  const [loadedSettings, setLoadedSettings] = useState(settings);
  const form = useForm<AppSettings>({ defaultValues: loadedSettings });
  const { reset, formState: { isDirty } } = form;
  const settingsChanged = settings !== loadedSettings;

  const loadSettings = useCallback((nextSettings: AppSettings) => {
    reset(nextSettings);
    setLoadedSettings(nextSettings);
  }, [reset]);

  useEffect(() => {
    if (settingsChanged && !isDirty) {
      loadSettings(settings);
    }
  }, [isDirty, loadSettings, settings, settingsChanged]);

  const [retentionMode, retentionDays] = useWatch({
    control: form.control,
    name: ["photoRetentionMode", "photoRetentionDays"],
  });
  const save = useMutation({
    mutationFn: saveSettings,
    onMutate: () => queryClient.cancelQueries({ queryKey: settingsQueryKey }),
    onSuccess: (saved) => {
      const cached = queryClient.setQueryData<AppSettings>(settingsQueryKey, saved);
      loadSettings(cached ?? saved);
    },
  });

  const canSubmit = canSave && !save.isPending && !settingsChanged && isDirty;

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        if (!canSubmit) return;

        const changingDeletePolicy = values.photoRetentionMode === "Delete" &&
          (settings.photoRetentionMode !== "Delete" || settings.photoRetentionDays !== values.photoRetentionDays);

        if (changingDeletePolicy && !window.confirm(
          `Save a policy to permanently delete photos after ${values.photoRetentionDays} days sold?`,
        )) {
          return;
        }

        save.mutate({
          ...values,
          photoRetentionDays: values.photoRetentionMode === "Keep" ? settings.photoRetentionDays : values.photoRetentionDays,
        });
      })}
    >
      <fieldset className="space-y-6" disabled={save.isPending}>
        {settingsChanged && isDirty ? (
          <div className="space-y-2 rounded-xl border border-amber-200 bg-amber-50 p-3">
            <p className="text-sm text-amber-900" role="alert">
              Settings changed in another session. Load the latest settings before saving.
            </p>
            <Button disabled={!canSave} onClick={() => loadSettings(settings)} type="button" variant="outline">
              Discard edits and load latest
            </Button>
          </div>
        ) : null}

        <Card>
          <CardHeader>
            <CardTitle>LM Studio</CardTitle>
            <CardDescription>Set up the model server you want to use for listing drafts.</CardDescription>
          </CardHeader>
          <CardContent className="space-y-4">
            <div className="grid gap-4 sm:grid-cols-2">
              <div className="space-y-2">
                <Label htmlFor="lm-studio-base-url">Base URL</Label>
                <Input
                  id="lm-studio-base-url"
                  type="url"
                  maxLength={2048}
                  placeholder="http://192.168.1.20:1234"
                  className="h-12 text-base"
                  {...form.register("lmStudioBaseUrl")}
                />
              </div>
              <div className="space-y-2">
                <Label htmlFor="lm-studio-model">Model identifier</Label>
                <Input id="lm-studio-model" maxLength={200} className="h-12 text-base" {...form.register("lmStudioModel")} />
              </div>
              <div className="space-y-2">
                <Label htmlFor="lm-studio-timeout">Timeout in seconds</Label>
                <Input
                  id="lm-studio-timeout"
                  type="number"
                  min={1}
                  required
                  className="h-12 text-base"
                  {...form.register("lmStudioTimeoutSeconds", { valueAsNumber: true })}
                />
              </div>
              <div className="space-y-2">
                <Label htmlFor="lm-studio-max-images">Max images per request</Label>
                <Input
                  id="lm-studio-max-images"
                  type="number"
                  min={1}
                  required
                  className="h-12 text-base"
                  {...form.register("lmStudioMaxImages", { valueAsNumber: true })}
                />
              </div>
            </div>
            <div className="flex flex-wrap items-center gap-3">
              <Button type="button" variant="outline" disabled>Test connection</Button>
              <p className="text-sm text-muted-foreground">Connection testing becomes available with LM Studio generation.</p>
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Listing defaults</CardTitle>
          </CardHeader>
          <CardContent className="space-y-4">
            <div className="space-y-2">
              <Label htmlFor="default-pickup-note">Default pickup note</Label>
              <Textarea id="default-pickup-note" maxLength={500} className="min-h-24 text-base" {...form.register("defaultPickupNote")} />
            </div>
            <div className="grid gap-4 sm:grid-cols-2">
              <div className="space-y-2">
                <Label htmlFor="settings-currency">Currency code</Label>
                <Input
                  id="settings-currency"
                  required
                  pattern="[A-Za-z]{3}"
                  title="Enter a three-letter currency code such as USD."
                  maxLength={3}
                  className="h-12 text-base"
                  {...form.register("currency")}
                />
              </div>
              <div className="space-y-2">
                <Label htmlFor="settings-locale">Locale</Label>
                <Input id="settings-locale" required maxLength={100} placeholder="en-US" className="h-12 text-base" {...form.register("locale")} />
              </div>
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Photo retention</CardTitle>
            <CardDescription>Save a policy for sold items. Photo cleanup is pending.</CardDescription>
          </CardHeader>
          <CardContent className="space-y-4">
            <div className="grid gap-4 sm:grid-cols-2">
              <div className="space-y-2">
                <Label htmlFor="photo-retention-mode">Retention mode</Label>
                <Select id="photo-retention-mode" className="h-12 text-base" {...form.register("photoRetentionMode")}>
                  {photoRetentionModes.map((mode) => <option key={mode} value={mode}>{mode}</option>)}
                </Select>
              </div>
              <div className="space-y-2">
                <Label htmlFor="photo-retention-days">Days after sale</Label>
                <Input
                  id="photo-retention-days"
                  type="number"
                  min={1}
                  required
                  disabled={retentionMode === "Keep"}
                  className="h-12 text-base"
                  {...form.register("photoRetentionDays", { valueAsNumber: true })}
                />
              </div>
            </div>
            <p className="text-sm text-muted-foreground" aria-live="polite">
              {describeRetention(retentionMode, retentionDays)}
            </p>
          </CardContent>
        </Card>

        <div className="flex flex-wrap items-center justify-end gap-3">
          {save.error ? <p className="text-sm text-red-600" role="alert">{save.error.message}</p> : null}
          {save.isSuccess && !isDirty && !settingsChanged ? <p className="text-sm text-muted-foreground" role="status">Settings saved.</p> : null}
          <Button type="submit" disabled={!canSubmit}>{save.isPending ? "Saving..." : "Save settings"}</Button>
        </div>
      </fieldset>
    </form>
  );
}

function describeRetention(mode: AppSettings["photoRetentionMode"], days: number) {
  if (mode === "Keep") return "Keep photos for sold items indefinitely.";
  if (!Number.isInteger(days) || days < 1) return "Enter how many days to wait after a sale.";

  const action = mode === "Archive" ? "Move photos to the archive" : "Permanently delete photos";
  return `${action} ${days} ${days === 1 ? "day" : "days"} after a sale.`;
}
