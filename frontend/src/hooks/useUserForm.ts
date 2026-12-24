import { useCallback, useEffect, useMemo, useState } from "react";
import { t } from "../lib/i18n";
import { api } from "../api";
import type { UserDto } from "../api/dto";
import { messageOf } from "../lib/errors";
import { toast } from "../lib/ui";
import { useEntityForm } from "./useEntityForm";
import type { EntityFormState, Validate } from "./useEntityForm";

export interface UserFormValues {
  name: string;
  email: string;
  password: string;
  locked: boolean;
  passwordNeverExpires: boolean;
  syncMailcow: boolean;
}

export interface UserFormState extends EntityFormState<UserFormValues> {
  isEdit: boolean;
  aliases: string[];
  aliasDraft: string;
  aliasError: string | null;
  aliasesAvailable: boolean;
  aliasesLoading: boolean;
  aliasesMessage: string | null;
  syncAvailable: boolean;
  syncMessage: string | null;
  setAliasDraft: (value: string) => void;
  addAlias: () => void;
  removeAlias: (address: string) => void;
}

export interface UseUserFormOptions {
  /** null means creating a new user. */
  user: UserDto | null;
  onSaved: () => void;
  onClose: () => void;
}

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

// Client-side validation catches only what is visible without the directory: required fields, and
// something plainly not an email in the email field. The backend is the source of truth (password
// length, domain policy, uniqueness), so its error is shown as it is rather than replaced by one
// of ours.
function makeValidate(isEdit: boolean): Validate<UserFormValues> {
  return (values) => {
    const errors: ReturnType<Validate<UserFormValues>> = {};
    if (values.name.trim() === "") errors.name = t("login.errorNameRequired");

    if (!isEdit && values.email.trim() === "") {
      errors.email = t("users.errorEmailRequired");
    } else if (values.email.trim() !== "" && !EMAIL_RE.test(values.email.trim())) {
      errors.email = t("users.errorEmailInvalid");
    }

    if (!isEdit && values.password === "") errors.password = t("users.errorPasswordRequired");
    return errors;
  };
}

/** The user form = the shared useEntityForm plus the rules specific to a user. */
export function useUserForm({ user, onSaved, onClose }: UseUserFormOptions): UserFormState {
  const isEdit = user !== null;
  const validate = useMemo<Validate<UserFormValues>>(() => makeValidate(isEdit), [isEdit]);

  const [aliases, setAliases] = useState<string[]>([]);
  const [aliasDraft, setAliasDraft] = useState("");
  const [aliasError, setAliasError] = useState<string | null>(null);
  const [aliasesAvailable, setAliasesAvailable] = useState(false);
  const [aliasesLoading, setAliasesLoading] = useState(isEdit);
  const [aliasesMessage, setAliasesMessage] = useState<string | null>(null);
  const [mailbox, setMailbox] = useState<string | null>(user?.email ?? null);
  const [syncAvailable, setSyncAvailable] = useState(false);
  const [syncLoaded, setSyncLoaded] = useState(user !== null);
  const [syncMessage, setSyncMessage] = useState<string | null>(null);

  useEffect(() => {
    if (user !== null) return;

    let cancelled = false;
    api.users
      .getMailcowSyncAvailability()
      .then((result) => {
        if (cancelled) return;
        setSyncAvailable(result.available);
        setSyncMessage(result.available ? null : (result.message ?? t("users.syncMailcowUnavailable")));
      })
      .catch((error: unknown) => {
        if (cancelled) return;
        setSyncAvailable(false);
        setSyncMessage(messageOf(error, t("users.syncMailcowUnavailable")));
      })
      .finally(() => {
        if (!cancelled) setSyncLoaded(true);
      });

    return () => {
      cancelled = true;
    };
  }, [user]);

  useEffect(() => {
    if (user === null) return;

    let cancelled = false;
    setAliasesLoading(true);

    api.users
      .getMailcowAliases(user.id)
      .then((result) => {
        if (cancelled) return;
        setAliasesAvailable(result.available);
        setAliases(result.aliases);
        setMailbox(result.mailbox);
        setAliasesMessage(result.available ? null : (result.message ?? t("users.aliasesUnavailable")));
      })
      .catch((error: unknown) => {
        if (cancelled) return;
        setAliasesAvailable(false);
        setAliases([]);
        setAliasesMessage(messageOf(error, t("users.aliasesLoadFailed")));
      })
      .finally(() => {
        if (!cancelled) setAliasesLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [user]);

  const addAlias = useCallback((): void => {
    const address = aliasDraft.trim().toLowerCase();
    if (address === "") return;

    if (!EMAIL_RE.test(address)) {
      setAliasError(t("users.aliasInvalid"));
      return;
    }

    const currentMailbox = (mailbox ?? user?.email ?? "").trim().toLowerCase();
    if (currentMailbox !== "" && address === currentMailbox) {
      setAliasError(t("users.aliasIsMailbox"));
      return;
    }

    if (aliases.some((item) => item.toLowerCase() === address)) {
      setAliasError(t("users.aliasDuplicate"));
      return;
    }

    setAliases((current) => [...current, address].sort((a, b) => a.localeCompare(b)));
    setAliasDraft("");
    setAliasError(null);
  }, [aliasDraft, aliases, mailbox, user]);

  const removeAlias = useCallback((address: string): void => {
    setAliases((current) => current.filter((item) => item !== address));
    setAliasError(null);
  }, []);

  const onSubmit = useCallback(
    async (values: UserFormValues): Promise<void> => {
      if (user !== null) {
        await api.users.update(user.id, {
          name: values.name.trim(),
          // An empty field on update means "leave it alone", so it is not sent at all.
          email: values.email.trim() || undefined,
          password: values.password || undefined,
          locked: values.locked,
          passwordNeverExpires: values.passwordNeverExpires,
          // Only send aliases when Mailcow answered. Otherwise a failed read would wipe them.
          ...(aliasesAvailable ? { aliases } : {}),
        });
        toast(t("users.saved"), { type: "success" });
      } else {
        await api.users.create({
          name: values.name.trim(),
          email: values.email.trim(),
          password: values.password,
          syncMailcow: values.syncMailcow && syncAvailable,
        });
        toast(t("users.created"), { type: "success" });
      }
    },
    [aliases, aliasesAvailable, syncAvailable, user]
  );

  const onSuccess = useCallback((): void => {
    onSaved();
    onClose();
  }, [onClose, onSaved]);

  const form = useEntityForm<UserFormValues>({
    initialValues: {
      name: user?.name ?? "",
      email: user?.email ?? "",
      // A password never comes back from the directory and is never prefilled into the form.
      password: "",
      locked: user?.locked === true,
      passwordNeverExpires: user?.passwordNeverExpires === true,
      syncMailcow: user === null,
    },
    validate,
    onSubmit,
    onSuccess,
  });

  useEffect(() => {
    if (user !== null || !syncLoaded) return;
    if (!syncAvailable) form.setField("syncMailcow", false);
  }, [form.setField, syncAvailable, syncLoaded, user]);

  return {
    isEdit,
    aliases,
    aliasDraft,
    aliasError,
    aliasesAvailable,
    aliasesLoading,
    aliasesMessage,
    syncAvailable,
    syncMessage,
    setAliasDraft,
    addAlias,
    removeAlias,
    ...form,
  };
}
