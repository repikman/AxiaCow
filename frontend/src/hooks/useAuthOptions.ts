import { useEffect, useState } from "react";
import { api } from "../api";

export interface AuthOptionsState {
  /**
   * False until the API says otherwise. A failed or unfinished read keeps Register hidden:
   * the fork default is that an unauthenticated caller cannot create an account.
   */
  readonly allowSelfRegistration: boolean;
}

/**
 * What the sign-in screen may offer. The console asks the API rather than assuming, so a
 * deployment that turns Auth:AllowSelfRegistration on still gets a Register tab, and the
 * default stand does not.
 */
export function useAuthOptions(apiBaseUrl: string): AuthOptionsState {
  const [allowSelfRegistration, setAllowSelfRegistration] = useState(false);

  useEffect(() => {
    let cancelled = false;
    setAllowSelfRegistration(false);

    void (async (): Promise<void> => {
      try {
        const options = await api.auth.options();
        if (!cancelled) setAllowSelfRegistration(options.allowSelfRegistration === true);
      } catch {
        if (!cancelled) setAllowSelfRegistration(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [apiBaseUrl]);

  return { allowSelfRegistration };
}
