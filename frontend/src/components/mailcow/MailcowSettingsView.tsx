import type { ChangeEvent, FormEvent, JSX } from "react";
import { t } from "../../lib/i18n";
import type { FormErrors } from "../../hooks/useEntityForm";
import type { ListStatus } from "../../hooks/usePagedList";
import { PageHeader } from "../PageHeader";
import { Card, ErrorBanner, FormHint, FormRow, InfoBanner, Spinner } from "../primitives";

export interface MailcowSettingsFormValues {
  baseUrl: string;
  apiKey: string;
  skipTlsVerify: boolean;
  timeoutSeconds: string;
  enabled: boolean;
}

export interface MailcowSettingsViewProps {
  status: ListStatus;
  error: string | null;
  values: MailcowSettingsFormValues;
  errors: FormErrors<MailcowSettingsFormValues>;
  apiKeySet: boolean;
  submitError: string | null;
  isSubmitting: boolean;
  isTesting: boolean;
  testMessage: string | null;
  testSucceeded: boolean | null;
  onFieldChange: <K extends keyof MailcowSettingsFormValues>(
    field: K,
    value: MailcowSettingsFormValues[K]
  ) => void;
  onSubmit: (event?: FormEvent<HTMLFormElement>) => void;
  onTest: () => void;
}

export function MailcowSettingsView({
  status,
  error,
  values,
  errors,
  apiKeySet,
  submitError,
  isSubmitting,
  isTesting,
  testMessage,
  testSucceeded,
  onFieldChange,
  onSubmit,
  onTest,
}: MailcowSettingsViewProps): JSX.Element {
  return (
    <div className="page">
      <PageHeader title={t("nav.mailcow")} hint={t("mailcow.hint")} />

      {status === "loading" && <Spinner />}
      {status === "error" && <ErrorBanner>{error}</ErrorBanner>}
      {status === "ready" && (
        <Card>
          <Card.Body>
            <form onSubmit={onSubmit}>
              <FormRow label={t("mailcow.baseUrl")} hint={t("mailcow.baseUrlHint")} error={errors.baseUrl}>
                <input
                  type="url"
                  value={values.baseUrl}
                  onChange={(event: ChangeEvent<HTMLInputElement>) =>
                    onFieldChange("baseUrl", event.target.value)
                  }
                  autoComplete="off"
                />
              </FormRow>

              <FormRow
                label={t("mailcow.apiKey")}
                hint={apiKeySet ? t("mailcow.apiKeySet") : t("mailcow.apiKeyMissing")}
              >
                <input
                  type="password"
                  value={values.apiKey}
                  onChange={(event: ChangeEvent<HTMLInputElement>) =>
                    onFieldChange("apiKey", event.target.value)
                  }
                  autoComplete="new-password"
                  placeholder={apiKeySet ? t("mailcow.apiKeyPlaceholder") : undefined}
                />
              </FormRow>

              <div className="form-row">
                <label className="checkbox">
                  <input
                    type="checkbox"
                    checked={values.skipTlsVerify}
                    onChange={(event: ChangeEvent<HTMLInputElement>) =>
                      onFieldChange("skipTlsVerify", event.target.checked)
                    }
                  />{" "}
                  {t("mailcow.skipTls")}
                </label>
                <FormHint>{t("mailcow.skipTlsHint")}</FormHint>
              </div>

              <FormRow label={t("mailcow.timeout")} hint={t("mailcow.timeoutHint")} error={errors.timeoutSeconds}>
                <input
                  type="number"
                  min={5}
                  max={120}
                  value={values.timeoutSeconds}
                  onChange={(event: ChangeEvent<HTMLInputElement>) =>
                    onFieldChange("timeoutSeconds", event.target.value)
                  }
                />
              </FormRow>

              <div className="form-row">
                <label className="checkbox">
                  <input
                    type="checkbox"
                    checked={values.enabled}
                    onChange={(event: ChangeEvent<HTMLInputElement>) =>
                      onFieldChange("enabled", event.target.checked)
                    }
                  />{" "}
                  {t("mailcow.enabled")}
                </label>
                <FormHint>{t("mailcow.enabledHint")}</FormHint>
              </div>

              {submitError !== null && <ErrorBanner>{submitError}</ErrorBanner>}
              {testMessage !== null &&
                (testSucceeded ? <InfoBanner>{testMessage}</InfoBanner> : <ErrorBanner>{testMessage}</ErrorBanner>)}

              <div className="topbar__actions" style={{ marginTop: "16px" }}>
                <button type="button" className="btn" onClick={onTest} disabled={isTesting || isSubmitting}>
                  {isTesting ? t("mailcow.testing") : t("mailcow.test")}
                </button>
                <button type="submit" className="btn btn--primary" disabled={isSubmitting || isTesting}>
                  {isSubmitting ? t("common.saving") : t("common.save")}
                </button>
              </div>
            </form>
          </Card.Body>
        </Card>
      )}
    </div>
  );
}
