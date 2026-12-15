import { KeyRound, Mail, Smartphone } from "lucide-react-native";

import type { AuthMethod, AuthProvider } from "./types";

export const authMethods = [
  { id: "password", label: "Пароль", icon: KeyRound },
  { id: "email-code", label: "Код на почту", icon: Mail },
  { id: "sms", label: "SMS", icon: Smartphone },
] as const satisfies readonly { id: AuthMethod; label: string; icon: typeof KeyRound }[];

export const authProviders: readonly AuthProvider[] = ["Google", "Apple"];
