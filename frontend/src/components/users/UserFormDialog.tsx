import type { ChangeEvent, FormEvent, JSX, KeyboardEvent } from "react";
import { t } from "../../lib/i18n";
import type { FormErrors } from "../../hooks/useEntityForm";
import type { UserFormValues } from "../../hooks/useUserForm";
import { Modal } from "../Modal";
import { ErrorBanner, FormHint, FormRow, InfoBanner } from "../primitives";

export interface UserFormDialogProps {
  isEdit: boolean;
  values: UserFormValues;
  errors: FormErrors<UserFormValues>;
  submitError: string | null;
  isSubmitting: boolean;
  aliases: string[];
  aliasDraft: string;
  aliasError: string | null;
  aliasesAvailable: boolean;
  aliasesLoading: boolean;
  aliasesMessage: string | null;
  syncAvailable: boolean;
  syncMessage: string | null;
  /** The value type is inferred from the field name: onFieldChange("name", 42) does not compile. */
  onFieldChange: <K extends keyof UserFormValues>(field: K, value: UserFormValues[K]) => void;
  onAliasDraftChange: (value: string) => void;
  onAddAlias: () => void;
  onRemoveAlias: (address: string) => void;
  onSubmit: (event?: FormEvent<HTMLFormElement>) => void;
  onClose: () => void;
}

/**
 * The create/edit form — markup and the binding of values to handlers, nothing else. The values,
 * the field errors and the submitting flag come from useUserForm.
 */
export function UserFormDialog({
  isEdit,
  values,
  errors,
  submitError,
  isSubmitting,
  aliases,
  aliasDraft,
  aliasError,
  aliasesAvailable,
  aliasesLoading,
  aliasesMessage,
  syncAvailable,
  syncMessage,
  onFieldChange,
  onAliasDraftChange,
  onAddAlias,
  onRemoveAlias,
  onSubmit,
  onClose,
}: UserFormDialogProps): JSX.Element {
  const onInput =
    (field: "name" | "email" | "password") =>
    (event: ChangeEvent<HTMLInputElement>): void =>
      onFieldChange(field, event.target.value);

  const onAliasKey = (event: KeyboardEvent<HTMLInputElement>): void => {
    if (event.key !== "Enter") return;
    event.preventDefault();
    onAddAlias();
  };

  return (
    <Modal title={isEdit ? t("users.dialogEdit") : t("users.dialogCreate")} onClose={onClose}>
      <form className="form-grid" onSubmit={onSubmit} noValidate>
        <FormRow label={t("common.name")} error={errors.name}>
          <input type="text" value={values.name} autoFocus onChange={onInput("name")} />
        </FormRow>

        <FormRow label="Email" error={errors.email}>
          <input type="email" value={values.email} onChange={onInput("email")} />
        </FormRow>

        <FormRow
          label={isEdit ? t("users.passwordKeep") : t("users.password")}
          error={errors.password}
        >
          <input
            type="password"
            value={values.password}
            autoComplete="new-password"
            onChange={onInput("password")}
          />
        </FormRow>

        {!isEdit && (
          <div className="form-row">
            <label className="checkbox">
              <input
                type="checkbox"
                checked={values.syncMailcow}
                disabled={!syncAvailable || isSubmitting}
                onChange={(event: ChangeEvent<HTMLInputElement>) =>
                  onFieldChange("syncMailcow", event.target.checked)
                }
              />{" "}
              {t("users.syncMailcow")}
            </label>
            <FormHint>{t("users.syncMailcowHint")}</FormHint>
            {!syncAvailable && syncMessage !== null && <InfoBanner>{syncMessage}</InfoBanner>}
          </div>
        )}

        {isEdit && (
          <>
            <div className="form-row">
              <label className="checkbox">
                <input
                  type="checkbox"
                  checked={values.locked}
                  onChange={(event: ChangeEvent<HTMLInputElement>) =>
                    onFieldChange("locked", event.target.checked)
                  }
                />{" "}
                {t("users.locked")}
              </label>
              <FormHint>{t("users.lockedHint")}</FormHint>
            </div>
            <div className="form-row">
              <label className="checkbox">
                <input
                  type="checkbox"
                  checked={values.passwordNeverExpires}
                  onChange={(event: ChangeEvent<HTMLInputElement>) =>
                    onFieldChange("passwordNeverExpires", event.target.checked)
                  }
                />{" "}
                {t("users.passwordNeverExpires")}
              </label>
              <FormHint>{t("users.passwordNeverExpiresHint")}</FormHint>
            </div>

            <div className="form-row">
              <span className="form-label">{t("users.aliases")}</span>
              <FormHint>{t("users.aliasesHint")}</FormHint>
              {aliasesLoading && <FormHint>{t("users.aliasesLoading")}</FormHint>}
              {!aliasesLoading && !aliasesAvailable && aliasesMessage !== null && (
                <InfoBanner>{aliasesMessage}</InfoBanner>
              )}
              {!aliasesLoading && aliasesAvailable && (
                <>
                  {aliases.length === 0 ? (
                    <FormHint>{t("users.aliasesEmpty")}</FormHint>
                  ) : (
                    <ul className="alias-list">
                      {aliases.map((address) => (
                        <li key={address}>
                          <span>{address}</span>
                          <button
                            type="button"
                            className="btn btn--sm"
                            onClick={() => onRemoveAlias(address)}
                            disabled={isSubmitting}
                          >
                            {t("users.aliasRemove")}
                          </button>
                        </li>
                      ))}
                    </ul>
                  )}
                  <div className="alias-add">
                    <input
                      type="email"
                      value={aliasDraft}
                      placeholder={t("users.aliasPlaceholder")}
                      onChange={(event: ChangeEvent<HTMLInputElement>) =>
                        onAliasDraftChange(event.target.value)
                      }
                      onKeyDown={onAliasKey}
                      disabled={isSubmitting}
                    />
                    <button
                      type="button"
                      className="btn"
                      onClick={onAddAlias}
                      disabled={isSubmitting}
                    >
                      {t("users.aliasAdd")}
                    </button>
                  </div>
                  {aliasError !== null && (
                    <div className="text-danger" style={{ fontSize: "12.5px" }}>
                      {aliasError}
                    </div>
                  )}
                </>
              )}
            </div>
          </>
        )}

        {submitError !== null && <ErrorBanner>{submitError}</ErrorBanner>}

        <Modal.Actions>
          <button type="button" className="btn" onClick={onClose} disabled={isSubmitting}>{t("common.cancel")}</button>
          <button type="submit" className="btn btn--primary" disabled={isSubmitting}>
            {isSubmitting ? t("common.saving") : isEdit ? t("common.save") : t("common.create")}
          </button>
        </Modal.Actions>
      </form>
    </Modal>
  );
}
