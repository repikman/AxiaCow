import { useCallback, useEffect, useState, type JSX } from "react";
import { api } from "../api";
import type { MailcowSettingsDto } from "../api/dto";
import {
  MailcowSettingsView,
  type MailcowSettingsFormValues,
} from "../components/mailcow/MailcowSettingsView";
import { useEntityForm } from "../hooks/useEntityForm";
import type { ListStatus } from "../hooks/usePagedList";
import { messageOf } from "../lib/errors";
import { t } from "../lib/i18n";
import { toast } from "../lib/ui";

function valuesFrom(dto: MailcowSettingsDto): MailcowSettingsFormValues {
  return {
    baseUrl: dto.baseUrl,
    apiKey: "",
    skipTlsVerify: dto.skipTlsVerify,
    timeoutSeconds: String(dto.timeoutSeconds),
    enabled: dto.enabled,
  };
}

export function MailcowSettingsPage(): JSX.Element {
  const [status, setStatus] = useState<ListStatus>("loading");
  const [error, setError] = useState<string | null>(null);
  const [apiKeySet, setApiKeySet] = useState(false);
  const [loaded, setLoaded] = useState<MailcowSettingsFormValues>({
    baseUrl: "",
    apiKey: "",
    skipTlsVerify: false,
    timeoutSeconds: "15",
    enabled: false,
  });
  const [isTesting, setIsTesting] = useState(false);
  const [testMessage, setTestMessage] = useState<string | null>(null);
  const [testSucceeded, setTestSucceeded] = useState<boolean | null>(null);

  useEffect(() => {
    let cancelled = false;
    setStatus("loading");
    setError(null);

    api.mailcow
      .getSettings()
      .then((dto) => {
        if (cancelled) return;
        setLoaded(valuesFrom(dto));
        setApiKeySet(dto.apiKeySet);
        setStatus("ready");
      })
      .catch((err: unknown) => {
        if (cancelled) return;
        setError(messageOf(err, t("mailcow.loadFailed")));
        setStatus("error");
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const onSubmit = useCallback(async (values: MailcowSettingsFormValues): Promise<void> => {
    const timeoutSeconds = Number.parseInt(values.timeoutSeconds, 10);
    const saved = await api.mailcow.updateSettings({
      baseUrl: values.baseUrl,
      apiKey: values.apiKey,
      skipTlsVerify: values.skipTlsVerify,
      timeoutSeconds,
      enabled: values.enabled,
    });
    setApiKeySet(saved.apiKeySet);
    setLoaded(valuesFrom(saved));
    toast(t("mailcow.saved"), { type: "success" });
  }, []);

  const form = useEntityForm<MailcowSettingsFormValues>({
    initialValues: loaded,
    validate: (values) => {
      const errors: Partial<Record<keyof MailcowSettingsFormValues, string>> = {};
      const timeout = Number.parseInt(values.timeoutSeconds, 10);
      if (!Number.isInteger(timeout) || timeout < 5 || timeout > 120) {
        errors.timeoutSeconds = t("mailcow.errorTimeout");
      }
      if (values.enabled && values.baseUrl.trim() === "") {
        errors.baseUrl = t("mailcow.errorUrl");
      }
      return errors;
    },
    onSubmit,
    errorFallback: t("common.saveFailed"),
  });

  useEffect(() => {
    form.setValues(loaded);
    // The form hook owns its own state; reload replaces it with what the API returned.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [loaded]);

  const onTest = useCallback(async (): Promise<void> => {
    setIsTesting(true);
    setTestMessage(null);
    setTestSucceeded(null);
    try {
      const timeoutSeconds = Number.parseInt(form.values.timeoutSeconds, 10);
      const payload: {
        baseUrl: string;
        skipTlsVerify: boolean;
        apiKey?: string;
        timeoutSeconds?: number;
      } = {
        baseUrl: form.values.baseUrl,
        skipTlsVerify: form.values.skipTlsVerify,
      };
      if (form.values.apiKey !== "") payload.apiKey = form.values.apiKey;
      if (Number.isInteger(timeoutSeconds)) payload.timeoutSeconds = timeoutSeconds;
      const result = await api.mailcow.testSettings(payload);
      setTestSucceeded(result.success);
      setTestMessage(result.message);
    } catch (err: unknown) {
      setTestSucceeded(false);
      setTestMessage(messageOf(err, t("mailcow.testFailed")));
    } finally {
      setIsTesting(false);
    }
  }, [form.values]);

  return (
    <MailcowSettingsView
      status={status}
      error={error}
      values={form.values}
      errors={form.errors}
      apiKeySet={apiKeySet}
      submitError={form.submitError}
      isSubmitting={form.isSubmitting}
      isTesting={isTesting}
      testMessage={testMessage}
      testSucceeded={testSucceeded}
      onFieldChange={form.setField}
      onSubmit={form.submit}
      onTest={() => void onTest()}
    />
  );
}
